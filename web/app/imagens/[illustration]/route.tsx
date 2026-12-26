import { readFile } from "node:fs/promises";
import path from "node:path";
import { ImageResponse } from "next/og";
import { illustrationKeys, shareColor } from "@/features/dish";

const HEIGHT = 520;

/** All images are made during the build. */
export function generateStaticParams() {
  return illustrationKeys.map((illustration) => ({ illustration }));
}

/** Image for shared links and search engines: the drawing of the dish over its color. */
export async function GET(
  _: Request,
  { params }: RouteContext<"/imagens/[illustration]">,
) {
  const { illustration } = await params;
  // The key becomes part of a file name, so only the known ones are accepted.
  if (!illustrationKeys.includes(illustration))
    return new Response(null, { status: 404 });

  return new Response(await drawImage(illustration), {
    headers: { "Content-Type": "image/png" },
  });
}

/** Without the cache, each request would draw the image again. */
async function drawImage(illustration: string): Promise<ArrayBuffer> {
  "use cache";
  const file = path.join(
    process.cwd(),
    "features/dish/illustrations",
    `${illustration}.svg`,
  );
  const drawing = `data:image/svg+xml;base64,${(await readFile(file)).toString("base64")}`;
  const image = new ImageResponse(
    <div
      style={{
        display: "flex",
        width: "100%",
        height: "100%",
        alignItems: "center",
        justifyContent: "center",
        backgroundColor: shareColor(illustration),
      }}
    >
      {/* eslint-disable-next-line @next/next/no-img-element -- drawn into a PNG, not sent as HTML */}
      <img
        src={drawing}
        alt=""
        width={Math.round((HEIGHT * 320) / 230)}
        height={HEIGHT}
      />
    </div>,
    { width: 1200, height: 630 },
  );
  return image.arrayBuffer();
}
