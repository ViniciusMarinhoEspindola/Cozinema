import type { StaticImageData } from "next/image";
import generic from "./illustrations/generic.svg";
import lamen from "./illustrations/lamen-com-presunto.svg";
import omelete from "./illustrations/omelete-com-batata-chips.svg";
import onigiri from "./illustrations/onigiri.svg";
import porco from "./illustrations/porco-assado-de-batata.svg";
import ratatouille from "./illustrations/ratatouille-em-rodelas.svg";
import sanduiche from "./illustrations/sanduiche-com-pao-no-molho.svg";
import whiteRussian from "./illustrations/white-russian.svg";

export type Illustration = {
  image: StaticImageData;
  /** Class of the color behind the drawing. */
  background: string;
  /** The same color, for images made outside of the page. */
  color: string;
};

const genericIllustration: Illustration = {
  image: generic,
  background: "bg-dish-yellow",
  color: "#ffc94d",
};

/** By the "illustration" key of the API. */
const illustrations = new Map<string, Illustration>([
  [
    "lamen-com-presunto",
    { image: lamen, background: "bg-dish-sky", color: "#8fd3e8" },
  ],
  [
    "omelete-com-batata-chips",
    { image: omelete, background: "bg-dish-blue", color: "#9fb8f5" },
  ],
  [
    "porco-assado-de-batata",
    { image: porco, background: "bg-dish-yellow", color: "#ffc94d" },
  ],
  [
    "sanduiche-com-pao-no-molho",
    { image: sanduiche, background: "bg-dish-purple", color: "#c9a7f0" },
  ],
  ["onigiri", { image: onigiri, background: "bg-dish-pink", color: "#ffa9b8" }],
  [
    "ratatouille-em-rodelas",
    { image: ratatouille, background: "bg-dish-green", color: "#b6dc7a" },
  ],
  [
    "white-russian",
    { image: whiteRussian, background: "bg-dish-orange", color: "#ff9a6b" },
  ],
]);

/** A key without a drawing gets the generic one. */
export function getIllustration(key: string): Illustration {
  return illustrations.get(key) ?? genericIllustration;
}

const GENERIC_KEY = "generic";

/** Keys with an image for shared links, which are also the names of the files. */
export const illustrationKeys: readonly string[] = [
  ...illustrations.keys(),
  GENERIC_KEY,
];

/** Path of the image for shared links. */
export function shareImage(key: string): string {
  return `/imagens/${illustrations.has(key) ? key : GENERIC_KEY}`;
}

export function shareColor(key: string): string {
  return getIllustration(key).color;
}
