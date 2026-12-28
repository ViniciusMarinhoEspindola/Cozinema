// Stands in for Google in the browser tests, because its real login cannot be automated.
// Anyone can sign in as anyone here, so the API only accepts it in development.
import { createHash, generateKeyPairSync, sign } from "node:crypto";
import { createServer } from "node:http";

const INTERNAL = "http://login:9000";
const PUBLIC = process.env.PUBLIC_URL;
const { publicKey, privateKey } = generateKeyPairSync("rsa", {
  modulusLength: 2048,
});

const encode = (value) =>
  Buffer.from(JSON.stringify(value)).toString("base64url");
const decode = (value) =>
  JSON.parse(Buffer.from(value, "base64url").toString());
const escape = (text) =>
  text.replace(/[&<>"]/g, (character) => `&#${character.charCodeAt(0)};`);

function createToken(claims) {
  const now = Math.floor(Date.now() / 1000);
  const content = `${encode({ alg: "RS256", kid: "test", typ: "JWT" })}.${encode({ iss: INTERNAL, iat: now, exp: now + 300, ...claims })}`;
  return `${content}.${sign("RSA-SHA256", Buffer.from(content), privateKey).toString("base64url")}`;
}

/** Page where the person chooses the account. The request of the API goes along in the form. */
function authorizePage(query) {
  const back = new URL(query.get("redirect_uri"));
  back.search = new URLSearchParams({
    error: "access_denied",
    state: query.get("state"),
  });
  const hidden = [
    "redirect_uri",
    "state",
    "nonce",
    "code_challenge",
    "client_id",
  ]
    .map(
      (name) =>
        `<input type="hidden" name="${name}" value="${escape(query.get(name) ?? "")}">`,
    )
    .join("");
  return `<!doctype html><html lang="en"><title>Fake Google</title><h1>Fake Google</h1>
    <form action="/accept">${hidden}<label>Account <input name="account"></label><button>Accept</button></form>
    <a href="${escape(back.href)}">Refuse</a>`;
}

function accept(query) {
  const back = new URL(query.get("redirect_uri"));
  // The code carries the whole request, so the server keeps nothing.
  const code = encode(Object.fromEntries(query));
  back.search = new URLSearchParams({ code, state: query.get("state") });
  return back.href;
}

function exchange(form) {
  const request = decode(form.get("code"));
  const challenge = createHash("sha256")
    .update(form.get("code_verifier"))
    .digest("base64url");
  if (challenge !== request.code_challenge) return { error: "invalid_grant" };
  const { account, nonce, client_id: aud } = request;
  const id_token = createToken({
    aud,
    nonce,
    sub: `fake-${account}`,
    email: `${account}@example.com`,
    email_verified: true,
    name: account,
  });
  return {
    access_token: "unused",
    token_type: "Bearer",
    expires_in: 300,
    id_token,
  };
}

createServer(async (request, response) => {
  const { pathname, searchParams } = new URL(request.url, INTERNAL);
  const json = (value, status = 200) =>
    response
      .writeHead(status, { "Content-Type": "application/json" })
      .end(JSON.stringify(value));

  switch (pathname) {
    case "/.well-known/openid-configuration":
      return json({
        issuer: INTERNAL,
        authorization_endpoint: `${PUBLIC}/authorize`,
        token_endpoint: `${INTERNAL}/token`,
        jwks_uri: `${INTERNAL}/keys`,
      });
    case "/keys":
      return json({
        keys: [
          {
            ...publicKey.export({ format: "jwk" }),
            kid: "test",
            use: "sig",
            alg: "RS256",
          },
        ],
      });
    case "/authorize":
      return response
        .writeHead(200, { "Content-Type": "text/html" })
        .end(authorizePage(searchParams));
    case "/accept":
      return response.writeHead(302, { Location: accept(searchParams) }).end();
    case "/token": {
      let body = "";
      for await (const chunk of request) body += chunk;
      const answer = exchange(new URLSearchParams(body));
      return json(answer, answer.error ? 400 : 200);
    }
    default:
      return json({ error: "not_found" }, 404);
  }
}).listen(9000);
