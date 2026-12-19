import { useEffect, useState } from "react";

import type { Movie } from "../movie/movieTypes";
import type { OscarYear } from "../oscars/oscarTypes";
import type { Person } from "../person/personTypes";
import type { TvEpisode } from "../tvepisode/tvEpisodeTypes";
import type { TvSeason } from "../tvseason/tvSeasonTypes";
import type { TvSeries } from "../tvseries/tvSeriesTypes";
import { fetchApi } from "../user/session";
import {
  describeFailedLoad,
  describeFailedRequest,
  isJsonObject,
  UnexpectedAnswerError,
} from "../utilities/utilities";
import type { AspectRatio } from "./sharedTypes";

// The kinds of detail a panel can load, by the name used for them in messages
// (e.g. "Loading TV season failed…"). The name picks the response's type.
export interface DetailKinds {
  movie: Movie;
  person: Person;
  "TV series": TvSeries;
  "TV season": TvSeason;
  "TV episode": TvEpisode;
  Oscars: OscarYear[];
  "aspect ratios": AspectRatio[];
}

// The kinds that are a list of items; every other kind is a single item.
const LIST_KINDS: ReadonlySet<keyof DetailKinds> = new Set([
  "Oscars",
  "aspect ratios",
]);

// Checks that an answer is at least a list or an item, whichever its kind
// is, which is what the panels need to show it at all. The fields within are
// not checked: the backend and the types in DetailKinds are changed together,
// and the panels show "—" for whatever is missing.
function checkAnswer<K extends keyof DetailKinds>(
  answer: unknown,
  what: K,
): DetailKinds[K] | null {
  if (answer == null) return null;
  if (LIST_KINDS.has(what)) {
    if (!Array.isArray(answer)) throw new UnexpectedAnswerError("a list");
  } else if (!isJsonObject(answer)) {
    throw new UnexpectedAnswerError("an item");
  }
  // oxlint-disable-next-line typescript/no-unsafe-type-assertion -- only the answer's form is checked; its fields are taken on trust from the backend
  return answer as DetailKinds[K];
}

// Responses by URL, for as long as the page is open. A panel the user comes
// back to (e.g. with the browser's back button, from a panel opened from one
// of its cards) is then shown fully formed at once, which the panel
// transitions rely on (see ReplaceMode in useCardSelection). The backend
// caches the same responses for longer than this.
const cache = new Map<string, unknown>();

// For tests, which mock different responses for the same URL.
export function clearDetailDataCache() {
  cache.clear();
}

interface DetailData<K extends keyof DetailKinds> {
  url: string;
  data: DetailKinds[K] | null;
  error: string;
}

// Loads a detail panel's data from one of the /api/… URLs. `what` names the
// kind of item, for messages and for the type of the data (see DetailKinds).
export function useDetailData<K extends keyof DetailKinds>(
  url: string,
  what: K,
): { data: DetailKinds[K] | null; error: string } {
  const [state, setState] = useState<DetailData<K>>(() => ({
    url,
    // oxlint-disable-next-line typescript/no-unsafe-type-assertion -- the cache holds every kind by URL, and a URL only ever has answers of its own kind
    data: (cache.get(url) as DetailKinds[K] | undefined) ?? null,
    error: "",
  }));

  // A new URL means new data; sync during render so the very next paint
  // already reflects it (see "Adjusting some state when a prop changes" in
  // the React docs).
  if (state.url !== url) {
    setState({
      url,
      // oxlint-disable-next-line typescript/no-unsafe-type-assertion -- as above: a URL's cached answer is of its own kind
      data: (cache.get(url) as DetailKinds[K] | undefined) ?? null,
      error: "",
    });
  }

  useEffect(() => {
    if (cache.has(url)) return undefined;
    const controller = new AbortController();

    async function load() {
      try {
        const response = await fetchApi(url, { signal: controller.signal });
        if (!response.ok) {
          setState({
            url,
            data: null,
            error: await describeFailedLoad(`Loading ${what}`, response),
          });
          return;
        }
        const data = checkAnswer(await response.json(), what);
        if (data == null) {
          setState({
            url,
            data: null,
            error: `No ${what} details were found.`,
          });
          return;
        }
        cache.set(url, data);
        setState({ url, data, error: "" });
      } catch (error) {
        if (!controller.signal.aborted) {
          setState({
            url,
            data: null,
            error: describeFailedRequest(`Loading ${what}`, error),
          });
        }
      }
    }

    void load();
    return () => {
      controller.abort();
    };
  }, [url, what]);

  return state;
}
