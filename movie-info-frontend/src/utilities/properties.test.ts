// Property-based tests: instead of a handful of hand-picked examples,
// fast-check generates hundreds of random inputs per test (odd Unicode, empty
// strings, huge numbers...) and checks that a rule holds for all of them.
// When one fails, it reports the smallest input it could find that breaks
// the rule. The functions here all take text that comes from outside the app
// (TMDB, OMDB, the Oscars dataset, the address bar).
import fc from "fast-check";
import { describe, expect, it } from "vitest";

import {
  clampYearMonth,
  compareYearMonths,
  parseYearMonth,
} from "../movie/inflationUtils";
import {
  ordinal,
  splitNameIntoNominees,
  stripWritingCredit,
} from "../oscars/oscarUtils";
import { fuzzyMatches } from "../shared/fuzzyMatch";
import {
  getIntParam,
  getReturnPath,
  isWebUrl,
  loginPath,
  searchPath,
  withQueryParams,
} from "./utilities";

function pad(n: number, length: number): string {
  return String(n).padStart(length, "0");
}

// Without what a browser ignores when it reads an address: tabs and line
// breaks anywhere, and spaces and control characters at the start
function asBrowserReads(url: string): string {
  const read = url.replaceAll(/[\t\n\r]/g, "");
  let start = 0;
  while (start < read.length && read[start] <= " ") start++;
  return read.slice(start);
}

const yearMonth = fc.record({
  year: fc.integer({ min: 1800, max: 2200 }),
  month: fc.integer({ min: 1, max: 12 }),
});

describe("splitNameIntoNominees", () => {
  it("Should keep the credit text whole, whatever the nominees", () => {
    fc.assert(
      fc.property(
        fc.string({ minLength: 1 }),
        fc.array(fc.string()),
        (name, nominees) => {
          const parts = splitNameIntoNominees(name, nominees);
          expect(parts.map((part) => part.text).join("")).toBe(name);
        },
      ),
    );
  });

  it("Should only mark names it was given", () => {
    fc.assert(
      fc.property(fc.string(), fc.array(fc.string()), (name, nominees) => {
        const marked = splitNameIntoNominees(name, nominees).flatMap(
          (part) => part.nominee ?? [],
        );
        expect(nominees).toEqual(expect.arrayContaining(marked));
      }),
    );
  });

  it("Should find each nominee in a credit made of the nominees", () => {
    fc.assert(
      fc.property(
        fc.uniqueArray(fc.stringMatching(/^[A-Z][a-z]{2,8} [A-Z][a-z]{2,8}$/), {
          minLength: 1,
          maxLength: 5,
        }),
        (nominees) => {
          // A name within another ("Tom Hank" in "Tom Hanks") has no text of
          // its own to be found in
          fc.pre(
            nominees.every((a) =>
              nominees.every((b) => a === b || !b.includes(a)),
            ),
          );
          const parts = splitNameIntoNominees(nominees.join(" and "), nominees);
          expect(parts.flatMap((part) => part.nominee ?? [])).toEqual(nominees);
        },
      ),
    );
  });
});

describe("stripWritingCredit", () => {
  it("Should only ever drop text from the start", () => {
    fc.assert(
      fc.property(fc.string(), (name) => {
        expect(name.endsWith(stripWritingCredit(name))).toBe(true);
      }),
    );
  });

  it("Should drop a single lead-in before any name", () => {
    fc.assert(
      fc.property(
        fc.constantFrom("Written by", "Screenplay by", "Story by"),
        fc.stringMatching(/^[A-Z][a-z]{2,8} [A-Z][a-z]{2,8}$/),
        (leadIn, person) => {
          expect(stripWritingCredit(`${leadIn} ${person}`)).toBe(person);
        },
      ),
    );
  });
});

describe("ordinal", () => {
  it("Should be the number followed by one of the four suffixes", () => {
    fc.assert(
      fc.property(fc.nat(), (n) => {
        expect(ordinal(n)).toMatch(new RegExp(`^${String(n)}(st|nd|rd|th)$`));
      }),
    );
  });
});

describe("fuzzyMatches", () => {
  it("Should match a text against itself", () => {
    fc.assert(
      fc.property(fc.string(), (text) => {
        expect(fuzzyMatches(text, [text])).toBe(true);
      }),
    );
  });

  it("Should match any piece of a text", () => {
    fc.assert(
      fc.property(
        fc.stringMatching(/^[a-z]{1,30}$/),
        fc.nat(),
        fc.nat(),
        (text, a, b) => {
          const [start, end] = [a % text.length, b % text.length].toSorted(
            (x, y) => x - y,
          );
          expect(fuzzyMatches(text.slice(start, end + 1), [text])).toBe(true);
        },
      ),
    );
  });

  it("Should still match after other texts are added", () => {
    fc.assert(
      fc.property(
        fc.string(),
        fc.array(fc.string()),
        fc.array(fc.string()),
        (filter, texts, more) => {
          fc.pre(fuzzyMatches(filter, texts));
          expect(fuzzyMatches(filter, [...texts, ...more])).toBe(true);
        },
      ),
    );
  });
});

describe("parseYearMonth", () => {
  it("Should read back any date written as an ISO date", () => {
    fc.assert(
      fc.property(
        fc.integer({ min: 0, max: 9999 }),
        fc.integer({ min: 1, max: 12 }),
        fc.integer({ min: 1, max: 28 }),
        (year, month, day) => {
          const isoDate = `${pad(year, 4)}-${pad(month, 2)}-${pad(day, 2)}`;
          expect(parseYearMonth(isoDate)).toEqual({ year, month });
        },
      ),
    );
  });

  it("Should answer null or a real month for any text at all", () => {
    fc.assert(
      fc.property(fc.string(), (text) => {
        // (A stand-in month and year when the answer is null)
        const { year, month } = parseYearMonth(text) ?? { year: 0, month: 1 };
        expect(month).toBeGreaterThanOrEqual(1);
        expect(month).toBeLessThanOrEqual(12);
        expect(Number.isInteger(year)).toBe(true);
      }),
    );
  });
});

describe("clampYearMonth", () => {
  it("Should answer a month within the bounds", () => {
    fc.assert(
      fc.property(yearMonth, yearMonth, yearMonth, (date, a, b) => {
        const [earliest, latest] = [a, b].toSorted(compareYearMonths);
        const clamped = clampYearMonth(date, earliest, latest);
        expect(compareYearMonths(clamped, earliest)).toBeGreaterThanOrEqual(0);
        expect(compareYearMonths(clamped, latest)).toBeLessThanOrEqual(0);
      }),
    );
  });
});

describe("getReturnPath", () => {
  it("Should only ever return a path on this site, whatever the login page is asked to return to", () => {
    fc.assert(
      fc.property(fc.oneof(fc.string(), fc.webUrl()), (returnTo) => {
        // What a browser makes of the path, were it followed as a link from
        // the login page (without one, the login goes on to the search)
        const path = getReturnPath(returnTo) ?? "/search";
        expect(new URL(path, "https://movieinfo.dev/login").origin).toBe(
          "https://movieinfo.dev",
        );
      }),
    );
  });

  it("Should give back the page that the login page was opened for", () => {
    fc.assert(
      fc.property(
        fc.constantFrom("/search", "/movie/tt0111161", "/oscars", "/nonsense"),
        fc.string(),
        (pathname, query) => {
          const page = searchPath(query).replace("/search", pathname);
          const returnTo = new URL(
            loginPath(page),
            "https://movieinfo.dev",
          ).searchParams.get("returnTo");
          expect(getReturnPath(returnTo)).toBe(page);
        },
      ),
    );
  });
});

describe("isWebUrl", () => {
  it("Should only accept what a browser reads as http or https", () => {
    fc.assert(
      fc.property(fc.oneof(fc.string(), fc.webUrl()), (url) => {
        const looksLikeWeb = /^https?:/i.test(asBrowserReads(url));
        expect(isWebUrl(url) && !looksLikeWeb).toBe(false);
      }),
    );
  });

  it("Should accept web addresses", () => {
    fc.assert(
      fc.property(fc.webUrl(), (url) => {
        expect(isWebUrl(url)).toBe(true);
      }),
    );
  });

  it("Should refuse other kinds of address", () => {
    fc.assert(
      fc.property(
        fc.constantFrom("javascript:", "data:", "file:", "vbscript:", "blob:"),
        fc.string(),
        (scheme, rest) => {
          expect(isWebUrl(`${scheme}${rest}`)).toBe(false);
        },
      ),
    );
  });
});

describe("query parameters", () => {
  it("Should carry any search text through the address unchanged", () => {
    fc.assert(
      fc.property(fc.string({ minLength: 1 }), (query) => {
        const url = new URL(searchPath(query), "https://example.com");
        expect(url.pathname).toBe("/search");
        expect(url.searchParams.get("q")).toBe(query);
      }),
    );
  });

  it("Should set and remove parameters without disturbing the others", () => {
    const name = fc.stringMatching(/^[a-z]{1,8}$/);
    fc.assert(
      fc.property(
        fc.dictionary(name, fc.string()),
        fc.dictionary(name, fc.option(fc.string(), { nil: null })),
        (existing, updates) => {
          const path = withQueryParams(
            "/movie/tt0111161",
            new URLSearchParams(existing).toString(),
            updates,
          );
          const params = new URL(path, "https://example.com").searchParams;
          for (const [key, value] of Object.entries({
            ...existing,
            ...updates,
          })) {
            expect(params.get(key)).toBe(value);
          }
        },
      ),
    );
  });

  it("Should read a whole number back and refuse anything else", () => {
    fc.assert(
      fc.property(fc.oneof(fc.string(), fc.nat().map(String)), (value) => {
        const result = getIntParam(new URLSearchParams({ n: value }), "n");
        expect(result).toBe(/^\d+$/.test(value) ? Number(value) : null);
      }),
    );
  });
});
