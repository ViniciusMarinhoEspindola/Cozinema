import { useLayoutEffect, useRef } from "react";

/**
 * How many times the person left the page, to know, when an answer arrives, if they are still here. Next.js keeps
 * the last pages hidden, so what waits for the answer goes on.
 */
export function useExits() {
  const exits = useRef(0);
  useLayoutEffect(
    () => () => {
      exits.current += 1;
    },
    [],
  );
  return exits;
}
