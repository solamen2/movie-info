import type { ReactNode } from "react";

import { isWebUrl } from "../utilities/utilities";

// The "Homepage" fact of a panel: a link when the homepage is a web address,
// just its text when it is anything else (see isWebUrl), a dash when there is
// none
export function homepageFact(homepage: string | null): ReactNode {
  if (!homepage) return "—";
  if (!isWebUrl(homepage)) return homepage;
  return (
    <a href={homepage} target="_blank" rel="noopener">
      {homepage}
    </a>
  );
}
