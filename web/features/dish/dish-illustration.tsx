import Image from "next/image";
import { getIllustration } from "./illustrations";

/** Decorative: the name of the dish must be in text next to it. */
export function DishIllustration({
  illustration,
  className,
  loadFirst = false,
}: {
  illustration: string;
  className?: string;
  /** For the main image of a page: it does not wait for the layout and goes ahead of the other images. */
  loadFirst?: boolean;
}) {
  return (
    <Image
      src={getIllustration(illustration).image}
      alt=""
      width={320}
      height={230}
      unoptimized
      loading={loadFirst ? "eager" : "lazy"}
      fetchPriority={loadFirst ? "high" : undefined}
      className={className}
    />
  );
}
