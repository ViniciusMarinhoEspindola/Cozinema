import { type NextRequest, NextResponse } from "next/server";
import { apiOrigin } from "@/lib/api/origin";

/**
 * Sends /api to the API, so the browser only knows one address. Not in the "rewrites" of
 * next.config.ts, because those are fixed when the image is built.
 */
export function proxy(request: NextRequest) {
  const { pathname, search } = request.nextUrl;
  return NextResponse.rewrite(new URL(pathname + search, apiOrigin()));
}

export const config = { matcher: "/api/:path*" };
