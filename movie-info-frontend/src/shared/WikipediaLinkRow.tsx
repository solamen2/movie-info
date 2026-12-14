import ExternalLinkRow from "./ExternalLinkRow";

interface WikipediaLinkRowProps {
  // The item's Wikipedia page; null or "" when it has none (or the lookup
  // failed), which leaves the row out
  url: string | null;
}

// A detail panel's row for the item's Wikipedia page.
function WikipediaLinkRow({ url }: WikipediaLinkRowProps) {
  return (
    <ExternalLinkRow
      url={url ?? ""}
      label="Wikipedia:"
      copyAriaLabel="Copy Wikipedia link"
    />
  );
}

export default WikipediaLinkRow;
