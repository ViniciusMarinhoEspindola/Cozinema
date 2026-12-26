import Image from "next/image";
import { getIllustration } from "./illustrations";

/** Decorative: the name of the dish must be in text next to it. */
export function DishIllustration({
  illustration,
  className,
}: {
  illustration: string;
  className?: string;
}) {
  return (
    <Image
      src={getIllustration(illustration).image}
      alt=""
      width={320}
      height={230}
      unoptimized
      className={className}
    />
  );
}
