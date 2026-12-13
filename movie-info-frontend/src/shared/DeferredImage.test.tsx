import { act, render, screen } from "@testing-library/react";
import { afterEach, describe, expect, it, vi } from "vitest";

import DeferredImage from "./DeferredImage";

// What the observer calls back until the test has seen the real callback
const ignoreEntries: IntersectionObserverCallback = () => undefined;

describe("DeferredImage", () => {
  afterEach(() => {
    vi.unstubAllGlobals();
  });

  it("shows the image at once where there is no IntersectionObserver", () => {
    render(
      <DeferredImage
        src="/a.jpg"
        alt="A"
        className="image"
        placeholderClassName="placeholder"
      />,
    );

    expect(screen.getByAltText("A")).toHaveAttribute("src", "/a.jpg");
  });

  it("holds the image's place until it comes near the screen", () => {
    let notify = ignoreEntries;
    const unobserve = vi.fn<IntersectionObserver["unobserve"]>();
    vi.stubGlobal(
      "IntersectionObserver",
      class {
        constructor(callback: IntersectionObserverCallback) {
          notify = callback;
        }
        observe() {
          return undefined;
        }
        unobserve = unobserve;
      },
    );

    const { container } = render(
      <DeferredImage
        src="/a.jpg"
        alt="A"
        className="image"
        placeholderClassName="placeholder"
      />,
    );

    expect(screen.queryByAltText("A")).not.toBeInTheDocument();
    const placeholder = container.querySelector(".image.placeholder");
    expect(placeholder).toBeInTheDocument();

    act(() => {
      notify(
        // oxlint-disable-next-line typescript/no-unsafe-type-assertion -- a test double with only what DeferredImage reads of an entry
        [
          { target: placeholder, isIntersecting: false },
        ] as IntersectionObserverEntry[],
        // oxlint-disable-next-line typescript/no-unsafe-type-assertion -- DeferredImage doesn't use the observer it is called back with
        {} as IntersectionObserver,
      );
    });
    expect(screen.queryByAltText("A")).not.toBeInTheDocument();

    act(() => {
      notify(
        // oxlint-disable-next-line typescript/no-unsafe-type-assertion -- a test double with only what DeferredImage reads of an entry
        [
          { target: placeholder, isIntersecting: true },
        ] as IntersectionObserverEntry[],
        // oxlint-disable-next-line typescript/no-unsafe-type-assertion -- DeferredImage doesn't use the observer it is called back with
        {} as IntersectionObserver,
      );
    });
    expect(screen.getByAltText("A")).toHaveClass("image");
    expect(container.querySelector(".placeholder")).not.toBeInTheDocument();
    expect(unobserve).toHaveBeenCalledWith(placeholder);
  });
});
