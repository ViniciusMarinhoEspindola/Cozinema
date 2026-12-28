import { AccountLink } from "@/features/account";
import { SiteBar } from "./site-bar";

/** Top of every page except the home page, which shows the brand in full. */
export function SiteHeader() {
  return (
    <SiteBar>
      <AccountLink />
    </SiteBar>
  );
}
