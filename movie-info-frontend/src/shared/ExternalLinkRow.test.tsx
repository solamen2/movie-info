import { fireEvent, render, screen } from "@testing-library/react";
import { describe, expect, it } from "vitest";

import { mockClipboard } from "../../tests/mockClipboard";
import ExternalLinkRow from "./ExternalLinkRow";

const URL = "https://example.com/page?a=1&b=2";

// The rows themselves (which links a panel has, and where they lead) are
// tested with each panel; this is what every row's Copy button does.
describe("ExternalLinkRow", () => {
  it("Should copy the link as a hyperlink, with the plain URL as a fallback, and say so", async () => {
    const clipboard = mockClipboard();
    render(<ExternalLinkRow url={URL} copyAriaLabel="Copy IMDB link" />);

    fireEvent.click(screen.getByRole("button", { name: "Copy IMDB link" }));
    expect(await screen.findByText("Copied!")).toBeInTheDocument();
    expect(await clipboard.copiedHtml()).toBe(
      '<a href="https://example.com/page?a=1&amp;b=2">Link</a>',
    );
    expect(await clipboard.copiedText()).toBe(URL);
  });

  it("Should show that the copy failed when the clipboard is unavailable", async () => {
    mockClipboard({ reject: true });
    render(<ExternalLinkRow url={URL} />);

    fireEvent.click(screen.getByRole("button", { name: "Copy link" }));
    expect(await screen.findByText("Failed")).toBeInTheDocument();
  });
});
