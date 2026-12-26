import type { Metadata } from "next";

/** Read on each request: the same image of the site runs in more than one address. */
export function absoluteUrl(path: string): string {
  return new URL(path, process.env.SITE_URL ?? "http://localhost:3000").href;
}

/** What search engines and shared links show. "path" is the only address of this content. */
export function pageMetadata({
  title,
  description,
  path,
  image,
}: {
  title: Metadata["title"] & (string | { absolute: string });
  description: string;
  path: string;
  /** Path of a 1200 × 630 image. */
  image: string;
}): Metadata {
  const url = absoluteUrl(path);
  const plainTitle = typeof title === "string" ? title : title.absolute;
  return {
    title,
    description,
    alternates: { canonical: url },
    openGraph: {
      type: "website",
      locale: "pt_BR",
      siteName: "Cozinema",
      title: plainTitle,
      description,
      url,
      images: [{ url: absoluteUrl(image), width: 1200, height: 630, alt: "" }],
    },
    twitter: { card: "summary_large_image" },
  };
}
