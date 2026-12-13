import { describe, expect, it } from "vitest";

import {
  isWebUrl,
  describeFailedLoad,
  describeFailedRequest,
  describeFailedResponse,
  detailIdQuery,
  detailPath,
  displayAge,
  displayMoney,
  getAge,
  getErrorResponseMessage,
  isTmdbId,
} from "./utilities";

function response(body: string | null, status = 404) {
  return new Response(body, { status });
}

describe("getErrorResponseMessage", () => {
  it("Should return a JSON string body as-is (what Results.NotFound sends)", async () => {
    expect(
      await getErrorResponseMessage(
        response("\"Person for search 'nm1' was not found in the TMDB.\""),
      ),
    ).toBe("Person for search 'nm1' was not found in the TMDB.");
  });

  it.each([
    ['{"message":"Bad query"}', "Bad query"],
    [
      '{"error":"Not a valid IMDB ID for mock"}',
      "Not a valid IMDB ID for mock",
    ],
    ['{"title":"Not Found","status":404}', "Not Found"],
    ['{"detail":"Missing id"}', "Missing id"],
    // Problem details: the title only names the status
    [
      '{"title":"Bad Gateway","status":502,"detail":"The movie was found, but some of its details could not be loaded from IMDB or the TMDB."}',
      "The movie was found, but some of its details could not be loaded from IMDB or the TMDB.",
    ],
  ])(
    "Should pick the message out of the JSON object %s",
    async (body, expected) => {
      expect(await getErrorResponseMessage(response(body))).toBe(expected);
    },
  );

  it("Should return plain text bodies", async () => {
    expect(await getErrorResponseMessage(response("Service unavailable"))).toBe(
      "Service unavailable",
    );
  });

  it.each([
    ["empty", ""],
    ["whitespace", "   "],
    ["JSON without a message", '{"status":404}'],
    ["an empty JSON string", '""'],
    ["a web page", "<!doctype html><html><body>Bad Gateway</body></html>"],
    ["plain text too long to be a message", "at lambda_method67 ".repeat(20)],
  ])("Should return null for %s", async (_, body) => {
    expect(await getErrorResponseMessage(response(body))).toBeNull();
  });

  it("Should return null for a body sent as a web page", async () => {
    expect(
      await getErrorResponseMessage(
        new Response("Bad Gateway", {
          status: 502,
          headers: { "Content-Type": "text/html" },
        }),
      ),
    ).toBeNull();
  });
});

describe("describeFailedResponse", () => {
  it("Should include the message and end with a single period", async () => {
    expect(
      await describeFailedResponse(
        "Loading person",
        response('"Person was not found."'),
      ),
    ).toBe("Loading person failed with status 404: Person was not found.");
    expect(
      await describeFailedResponse(
        "Search",
        response('{"message":"Not a valid search query"}'),
      ),
    ).toBe("Search failed with status 404: Not a valid search query.");
  });

  it("Should fall back to the status alone", async () => {
    expect(
      await describeFailedResponse("Loading movie", response(null, 500)),
    ).toBe("Loading movie failed with status 500.");
  });

  it.each([
    [
      401,
      "Search failed because you are not logged in, or your login has expired. Please log in again.",
    ],
    [
      403,
      "Search failed because your account has not been enabled for this. If it has been enabled since you logged in, please log out and log in again.",
    ],
    [
      429,
      "Search failed because of too many requests in a short time. Please wait a moment and try again.",
    ],
  ])(
    "Should say what a %i means and what to do about it, for a failed response and a failed load alike",
    async (status, expected) => {
      expect(
        await describeFailedResponse("Search", response(null, status)),
      ).toBe(expected);
      expect(await describeFailedLoad("Search", response(null, status))).toBe(
        expected,
      );
    },
  );
});

describe("describeFailedRequest", () => {
  it("Should say the server could not be reached when fetch itself failed", () => {
    expect(
      describeFailedRequest("Loading movie", new TypeError("Failed to fetch")),
    ).toBe(
      "Loading movie failed because the server could not be reached. Please check your connection and try again.",
    );
  });

  it("Should say the answer could not be read for any other error", () => {
    expect(
      describeFailedRequest("Loading movie", new SyntaxError("Unexpected <")),
    ).toBe(
      "Loading movie failed because the server's answer could not be read. Please try again.",
    );
  });
});

describe("describeFailedLoad", () => {
  it("Should suggest another search when the response is a 404", async () => {
    expect(
      await describeFailedLoad(
        "Loading movie",
        response('{"message":"Movie was not found."}', 404),
      ),
    ).toBe(
      "Loading movie failed with status 404: Movie was not found. Please try another search.",
    );
  });

  it("Should suggest trying again for any other failed response", async () => {
    expect(await describeFailedLoad("Loading movie", response(null, 500))).toBe(
      "Loading movie failed with status 500. Please try again.",
    );
  });
});

describe("getAge", () => {
  // Local time, like the user's clock
  const today = new Date(2026, 8, 28);

  it.each([
    ["the birthday is still to come this year", "1977-12-25", 48],
    ["the birthday is tomorrow", "1977-09-29", 48],
    ["the birthday is today", "1977-09-28", 49],
    ["the birthday has passed this year", "1977-04-14", 49],
    ["the person is less than a year old", "2025-09-29", 0],
    ["the person was born today", "2026-09-28", 0],
  ])("Should round down to whole years when %s", (_, birthday, expected) => {
    expect(getAge(birthday, null, today)).toBe(expected);
  });

  it("Should use the local date, not the UTC date", () => {
    const lateEvening = new Date(2026, 8, 28, 23, 59, 59);
    const earlyMorning = new Date(2026, 8, 28, 0, 0, 0);
    expect(getAge("1977-09-28", null, lateEvening)).toBe(49);
    expect(getAge("1977-09-28", null, earlyMorning)).toBe(49);
    expect(getAge("1977-09-29", null, lateEvening)).toBe(48);
  });

  it("Should count a Feb 29 birthday from Mar 1 in years without one", () => {
    expect(getAge("2000-02-29", null, new Date(2026, 1, 28))).toBe(25);
    expect(getAge("2000-02-29", null, new Date(2026, 2, 1))).toBe(26);
    expect(getAge("2000-02-29", null, new Date(2028, 1, 29))).toBe(28);
  });

  it("Should use the age at death rather than today's age", () => {
    expect(getAge("1977-04-14", "2020-01-02", today)).toBe(42);
    expect(getAge("1977-04-14", "2020-04-14", today)).toBe(43);
    expect(getAge("2019-06-01", "2020-01-02", today)).toBe(0);
  });

  it.each([
    ["there is no birthday", null, null],
    ["there is no birthday but there is a deathday", null, "2020-01-02"],
    ["the birthday can't be read", "1977", null],
    ["the deathday can't be read", "1977-04-14", "2020"],
    ["the birthday is in the future", "2030-01-01", null],
    ["the deathday is before the birthday", "1977-04-14", "1970-01-01"],
  ])("Should return null when %s", (_, birthday, deathday) => {
    expect(getAge(birthday, deathday, today)).toBeNull();
  });
});

describe("displayAge", () => {
  it("Should show the age in parentheses", () => {
    expect(displayAge(49)).toBe("(49)");
    expect(displayAge(1)).toBe("(1)");
  });

  it("Should show '(<1)' for someone less than a year old", () => {
    expect(displayAge(0)).toBe("(<1)");
  });
});

describe("displayMoney", () => {
  it("Should format whole US dollars with thousands separators", () => {
    expect(displayMoney(25000000)).toBe("$25,000,000");
    expect(displayMoney(1)).toBe("$1");
  });

  it("Should round to whole dollars", () => {
    expect(displayMoney(25684345.59)).toBe("$25,684,346");
    expect(displayMoney(0.4)).toBe("$0");
  });

  it.each([
    ["no amount", 0],
    ["a negative amount", -5],
  ])("Should show a placeholder for %s", (_, value) => {
    expect(displayMoney(value)).toBe("—");
  });
});

describe("isTmdbId", () => {
  it.each([
    ["278", true],
    ["tt0111161", false],
    ["nm0000151", false],
    ["", false],
    ["12a", false],
  ])("Should say whether '%s' is a TMDB id: %s", (itemId, expected) => {
    expect(isTmdbId(itemId)).toBe(expected);
  });
});

describe("detailIdQuery", () => {
  it("Should ask for a TMDB id by tmdbId", () => {
    expect(detailIdQuery("278")).toBe("tmdbId=278");
  });

  it("Should ask for anything else by imdbId, URL-encoded", () => {
    expect(detailIdQuery("tt0111161")).toBe("imdbId=tt0111161");
    expect(detailIdQuery("a b")).toBe("imdbId=a+b");
  });
});

describe("detailPath", () => {
  it("Should build the detail URL from the panel kind, item id, and query", () => {
    expect(detailPath("movie", "tt0111161", "shawshank")).toBe(
      "/movie/tt0111161?q=shawshank",
    );
    expect(detailPath("person", "287", "")).toBe("/person/287");
  });
});

describe("isWebUrl", () => {
  it.each([
    "https://www.example.com/film",
    "http://example.com",
    "HTTPS://EXAMPLE.COM",
  ])("is true for the web address %s", (url) => {
    expect(isWebUrl(url)).toBe(true);
  });

  it.each([
    "javascript:alert(1)",
    " javascript:alert(1)",
    "JaVaScRiPt:alert(1)",
    "data:text/html,<script>alert(1)</script>",
    "vbscript:msgbox(1)",
    "file:///etc/passwd",
    "mailto:someone@example.com",
    "/logout",
    "www.example.com",
    "",
  ])("is false for %j", (url) => {
    expect(isWebUrl(url)).toBe(false);
  });
});
