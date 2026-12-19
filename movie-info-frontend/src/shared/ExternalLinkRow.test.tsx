import { fireEvent, render, screen, waitFor } from "@testing-library/react";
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

    const button = screen.getByRole("button", { name: "Copy IMDB link" });
    // Nothing to announce yet
    expect(screen.getByRole("status")).toBeEmptyDOMElement();

    fireEvent.click(button);
    // The button shows it, and the status says it to a screen reader, which
    // only ever hears the button's name
    await waitFor(() => {
      expect(screen.getByRole("status")).toHaveTextContent("Copied!");
    });
    expect(button).toHaveTextContent("Copied!");
    expect(await clipboard.copiedHtml()).toBe(
      '<a href="https://example.com/page?a=1&amp;b=2">Link</a>',
    );
    expect(await clipboard.copiedText()).toBe(URL);
  });

  it("Should show that the copy failed when the clipboard is unavailable", async () => {
    mockClipboard({ reject: true });
    render(<ExternalLinkRow url={URL} />);

    const button = screen.getByRole("button", { name: "Copy link" });
    fireEvent.click(button);
    await waitFor(() => {
      expect(screen.getByRole("status")).toHaveTextContent("Failed");
    });
    expect(button).toHaveTextContent("Failed");
  });

  it("Should not make a link, or offer to copy one, of a URL that is not a web address", () => {
    render(
      <ExternalLinkRow url="javascript:alert(1)" label="Wikipedia:">
        Some data
      </ExternalLinkRow>,
    );

    expect(screen.getByText("Some data")).toBeInTheDocument();
    expect(screen.queryByRole("link")).toBeNull();
    expect(screen.queryByRole("button")).toBeNull();
  });
});
