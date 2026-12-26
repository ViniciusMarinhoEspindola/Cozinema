import type { MetadataRoute } from "next";
import { connection } from "next/server";
import { absoluteUrl } from "@/lib/site";

/** Pages that must stay out of the results say so themselves, with "noindex". */
export default async function robots(): Promise<MetadataRoute.Robots> {
  // The address of the site is only known when it runs.
  await connection();
  return {
    rules: { userAgent: "*", allow: "/" },
    sitemap: absoluteUrl("/sitemap.xml"),
  };
}
