# movie-info

Small movie information app using info mainly from the [TMDB](https://www.themoviedb.org/), [OMDB](https://www.omdbapi.com/), and [IMDB](https://www.imdb.com/) APIs. Made by Ed Younskevicius (solamen2 AT gmail).

**NOTE:** I did not use AI to write virtually all of the text in this document (though AI did suggest a few wordings, generated the architecture diagrams (which I vetted and suggested many changes to), and helped some with the formatting).

## Using The App

If you'd like to see how the app works, please go to [movieinfo.dev](https://movieinfo.dev) (it may take a few seconds to spin up if no one has used it for a bit) and use these credentials:

- Email: `demo@example.com`
- Password: `Moviepass2@`

This account is heavily rate-limited, at roughly 30 requests per minute per user, and not much more than that across all users combined. But if the app isn't working after retrying for a couple of minutes, feel free to send me an email and I'll investigate.

## AI Usage During Development

- I did not use AI at all during the setup of the project, since I wanted to have a very good understanding of the basic architecture of the app and the technical tradeoffs I was making.
- After setting up the basic skeleton and fleshing out the backend by hand, I used Claude Code to help me code the frontend React pages quickly, since I have some experience with React already. After that, I added some extra features and lots of polish using AI for both the backend and frontend. I personally reviewed every change AI made, and sometimes re-prompted or made small changes myself. Commits and PRs that were totally (or even mostly) AI-created I have labeled with the prefix "AI-GENERATED:". I used Opus to start with, and later transitioned to Fable exclusively.
- All Git commit messages and PR descriptions were written myself by hand, without AI.
- As mentioned at the top, I did not use AI to write almost any of the text in this document. AI did generate the architecture diagrams (which I vetted myself afterwards and suggested many changes for), helped me format this document some, and suggested a few wordings, though.
- Also, this app is unlike most vibe-coded projects in many ways. In particular, I used AI to polish this code pretty seriously over the course of this whole last year (2026). UI tweaks, performance tuning, accessibility, light mode / dark mode, lots of security checks and fixes, and many other things have been polished in this codebase. Take a look at this README, the pull requests, or the running app using the credentials above and see for yourself.

## Contributions And Bug Reports

Sorry, this project does not accept contributions, since one of its main purposes is as a portfolio project to show my skills to potential employers. This purpose would be defeated by allowing contributors, so any PRs against it will be closed. Please feel free to fork it for your own purposes, however.

Bug reports are welcome, but please note I will address them using solely code I write myself, due what I said in the previous paragraph.

## Screenshots

Click screenshots to see them in full size.

### Desktop

<table>
  <tr>
    <td align="center"><p></p><p><b>Search results</b></p><p><a href="docs/screenshots/01_shawshank_search.webp"><img src="docs/screenshots/01_shawshank_search.webp" alt="Desktop: search results" width="800"></a></p><p></p></td>
  </tr>
</table>

<p></p>

<details>
  <summary><b>10 more desktop screenshots</b></summary>
  <p></p>

<table>
  <tr>
    <td align="center" width="50%"><p></p><p><b>Movie</b></p><p><a href="docs/screenshots/02_shawshank_main.webp"><img src="docs/screenshots/02_shawshank_main.webp" alt="Desktop: Movie panel" width="400"></a></p><p></p></td>
    <td align="center" width="50%"><p></p><p><b>Movie (details)</b></p><p><a href="docs/screenshots/03_shawshank_detail.webp"><img src="docs/screenshots/03_shawshank_detail.webp" alt="Desktop: Movie panel, details" width="400"></a></p><p></p></td>
  </tr>
  <tr>
    <td align="center" width="50%"><p></p><p><b>Person</b></p><p><a href="docs/screenshots/04_tim_robbins_main.webp"><img src="docs/screenshots/04_tim_robbins_main.webp" alt="Desktop: Person panel" width="400"></a></p><p></p></td>
    <td align="center" width="50%"><p></p><p><b>Person (details)</b></p><p><a href="docs/screenshots/05_tim_robbins_detail.webp"><img src="docs/screenshots/05_tim_robbins_detail.webp" alt="Desktop: Person panel, details" width="400"></a></p><p></p></td>
  </tr>
  <tr>
    <td align="center" width="50%"><p></p><p><b>TV series</b></p><p><a href="docs/screenshots/06_buffy_series_main.webp"><img src="docs/screenshots/06_buffy_series_main.webp" alt="Desktop: TV series panel" width="400"></a></p><p></p></td>
    <td align="center" width="50%"><p></p><p><b>TV series (details)</b></p><p><a href="docs/screenshots/07_buffy_series_detail.webp"><img src="docs/screenshots/07_buffy_series_detail.webp" alt="Desktop: TV series panel, details" width="400"></a></p><p></p></td>
  </tr>
  <tr>
    <td align="center" width="50%"><p></p><p><b>TV season</b></p><p><a href="docs/screenshots/08_buffy_season_6_main.webp"><img src="docs/screenshots/08_buffy_season_6_main.webp" alt="Desktop: TV season panel" width="400"></a></p><p></p></td>
    <td align="center" width="50%"><p></p><p><b>TV season (details)</b></p><p><a href="docs/screenshots/09_buffy_season_6_detail.webp"><img src="docs/screenshots/09_buffy_season_6_detail.webp" alt="Desktop: TV season panel, details" width="400"></a></p><p></p></td>
  </tr>
  <tr>
    <td align="center" width="50%"><p></p><p><b>TV episode</b></p><p><a href="docs/screenshots/10_buffy_once_more_main.webp"><img src="docs/screenshots/10_buffy_once_more_main.webp" alt="Desktop: TV episode panel" width="400"></a></p><p></p></td>
    <td align="center" width="50%"><p></p><p><b>TV episode (details)</b></p><p><a href="docs/screenshots/11_buffy_once_more_detail.webp"><img src="docs/screenshots/11_buffy_once_more_detail.webp" alt="Desktop: TV episode panel, details" width="400"></a></p><p></p></td>
  </tr>
</table>

<hr>

</details>

### Mobile

<table>
  <tr>
    <td align="center"><p></p><p><b>Search results</b></p><p><a href="docs/screenshots/13_shawshank_search_mobile.webp"><img src="docs/screenshots/13_shawshank_search_mobile.webp" alt="Mobile: Search results" width="300"></a></p><p></p></td>
  </tr>
</table>

<p></p>

<details>
  <summary><b>6 more mobile screenshots</b></summary>
  <p></p>

<table>
  <tr>
    <td align="center"><p></p><p><b>Search</b></p><p><a href="docs/screenshots/12_search_mobile.webp"><img src="docs/screenshots/12_search_mobile.webp" alt="Mobile: Search" width="240"></a></p><p></p></td>
    <td align="center"><p></p><p><b>Movie</b></p><p><a href="docs/screenshots/14_shawshank_main_mobile.webp"><img src="docs/screenshots/14_shawshank_main_mobile.webp" alt="Mobile: Movie panel" width="240"></a></p><p></p></td>
    <td align="center"><p></p><p><b>Person</b></p><p><a href="docs/screenshots/15_tim_robbins_main_mobile.webp"><img src="docs/screenshots/15_tim_robbins_main_mobile.webp" alt="Mobile: Person panel" width="240"></a></p><p></p></td>
  </tr>
  <tr>
    <td align="center"><p></p><p><b>TV series</b></p><p><a href="docs/screenshots/16_buffy_series_main_mobile.webp"><img src="docs/screenshots/16_buffy_series_main_mobile.webp" alt="Mobile: TV series panel" width="240"></a></p><p></p></td>
    <td align="center"><p></p><p><b>TV season</b></p><p><a href="docs/screenshots/17_buffy_season_6_main_mobile.webp"><img src="docs/screenshots/17_buffy_season_6_main_mobile.webp" alt="Mobile: TV season panel" width="240"></a></p><p></p></td>
    <td align="center"><p></p><p><b>TV episode</b></p><p><a href="docs/screenshots/18_buffy_once_more_main_mobile.webp"><img src="docs/screenshots/18_buffy_once_more_main_mobile.webp" alt="Mobile: TV episode panel" width="240"></a></p><p></p></td>
  </tr>
</table>

<hr>

</details>

## Architecture: Backend

<details>
  <summary><b>Show diagram</b></summary>

```mermaid
---
config:
  layout: dagre
---
flowchart TB
    browser["<b>Browser</b>"]

    subgraph image["Single Docker image · Azure Container Apps (stage, prod) / Fly.io (dev)"]
        subgraph app["ASP.NET Core 11 app (Kestrel)"]
            static["<b>Static files</b><br/>React + TypeScript SPA<br/>served from wwwroot"]
            endpoints["<b>Endpoint classes</b><br/>Minimal APIs under /api"]
            clients["<b>HttpClient classes</b>"]
            auth["<b>Auth + rate limiting</b><br/>ASP.NET Core Identity cookies<br/>Claims-based policies"]
            cache[("<b>IMemoryCache</b>")]
            ef["<b>EF Core</b><br/>User / auth info"]
        end
    end

    sources["<b>External data sources</b><br/>• TMDB (+ JustWatch)<br/>• OMDB<br/>• IMDB<br/>• Wikipedia<br/>• Wikidata<br/>• DLu/oscar_data<br/>• U.S. Bureau of Labor Statistics"]
    db[("<b>SQL Server</b><br/>Users, claims,<br/>data protection keys")]

    browser -- "HTTPS: page load" --> static
    endpoints -.- auth
    auth --> ef
    ef --> db
    static -- "1. /api call<br/>(HttpOnly cookie)" --> endpoints
    endpoints -- "2. method call" --> clients
    clients -- "3. HTTPS request" --> sources
    sources -- "4. JSON" --> clients
    clients -- "5. data models" --> endpoints
    endpoints -- "6. view models<br/>(as JSON)" --> static
    cache <-.-> endpoints
    cache <-.-> clients
```

</details>

### API

The backend APIs are served using an [ASP.Net Core](https://dotnet.microsoft.com/en-us/apps/aspnet) 11.0.1 app (written in C#, of course), using [minimal APIs](https://learn.microsoft.com/en-us/aspnet/core/tutorials/min-web-api?tabs=visual-studio). I've added some basic structure on top of those Minimal APIs to organize things, like moving the app.MapGet() calls into separate endpoint classes and having Program.cs organize its code into many functions.

### Deployment

The app is deployed using Docker; both the frontend and backend live in a single Docker image, because the frontend is copied as static files into wwwroot. Currently it is running as an [Azure Container App](https://azure.microsoft.com/en-us/products/container-apps) and pulls the image from [Docker Hub](https://hub.docker.com/). (I've used Azure Container Registry before, but I wanted to learn to use Docker Hub for this project.) I've also [deployed it via Docker on Fly.io](https://fly.io/docs/languages-and-frameworks/dockerfile/#deploy-your-app) (to learn the platform and test ease of multi-platform deployment), which dictated several other architecture decisions described later.

(For example, I've intentionally avoided using Azure Container Registry for the app registry, and avoided using a docker-compose.yaml file (and also avoided using multiple containers), since I wanted to be able to [run on Fly.io](https://fly.io/docs/languages-and-frameworks/dotnet/) or other services. fly.io does not currently support Docker Compose well, and also, not using Docker Compose has the benefit of keeping the app simple as a single image.)

A somewhat unusual feature of the app is that I build the Docker image using [Docker multi-platform builds](https://docs.docker.com/build/building/multi-platform/). The project's platforms are "linux/amd64,linux/arm64" so I can build a Docker image that will both work directly on my machine, and also on Azure and Fly.io, without changes, ensuring uniformity and ease of debugging.

### Data

Virtually all the data this app uses comes in from web requests in JSON format. None of this is ever persisted locally (though a few things are temporarily cached via [.NET's built-in IMemoryCache](https://learn.microsoft.com/en-us/aspnet/core/performance/caching/memory)), and the data are processed via JsonPropertyName annotations and calling JsonSerializer.Deserialize() to deserialize into data models (in HttpClient-derived classes). These data models are aggregated into view models in the endpoint classes and then serialized back out to JSON for this app's API calls.

The app uses a [SQL Server](https://learn.microsoft.com/en-us/sql/relational-databases/databases/databases) database to store a tiny bit of user configuration and login info. This is a bit of overkill, as it could have easily been handled using Azure Cache For Redis or SQLite (both which I have used before successfully), or other technologies as well. But I wanted to teach myself how to build an app using SQL Server from the ground up, and it works well so far.

Database operations are handled using [Entity Framework Core](https://learn.microsoft.com/en-us/ef/core/). I'm very comfortable using SQL directly, but I like EF Core, and I think it's a great fit for many apps, especially simple apps like this one.

(Two small notes: I develop this app on a Mac, so I run SQL Server locally using an official Docker image. Also, using SQL Server in Azure on fly.io -- due to IP address whitelisting requirements -- requires either [setting up a small proxy app](https://fly.io/docs/networking/egress-ips/#the-proxy-pattern-for-machine-scoped-static-egress-ips) or [paying for a static egress IP](https://community.fly.io/t/static-egress-ips-for-machines/22004). I chose the latter, since setting up the former is more complex and probably would cost about the same per year.)

### Secrets

The secrets for this app are stored in environment variables, which are handled (outside local dev) using the native secrets storage in [Azure Container Apps](https://learn.microsoft.com/en-us/azure/container-apps/manage-secrets?tabs=azure-portal) and [fly.io](https://fly.io/docs/apps/secrets/). Like some earlier choices in this document, this is to facilitate using multiple services; I initially got the proof of concept working using Azure Key Vault, but I wanted to remain service-agnostic, so I changed over to using environment variables for the secrets. It would be easy to switch back in the unlikely case anyone besides me ever works on this app.

### Authentication / Authorization

Authentication uses Secure, HttpOnly, and SameSite=Strict cookies generated by [ASP.NET Core Identity](https://learn.microsoft.com/en-us/aspnet/core/security/authentication/identity), and stores user credentials in the SQL Server db. (There's no need for more complex solutions like JWTs or OIDC in a simple, single-domain app like this one, and besides, I think modern [Backend For Frontends](https://learn.microsoft.com/en-us/azure/architecture/patterns/backends-for-frontends) apps make JWTs less necessary these days.) Only the login and register APIs are allowed, and users have to be manually enabled by me in the database to prevent security problems. ASP.NET Core stores keys that encrypt / sign login cookies in the database, so they can be shared between servers. These keys are, themselves, encrypted with a per-site certificate that is only stored in that site's secrets, so that database access alone is not enough to forge login cookies.

Authorization uses claims-based access control, which is added on using a [scaffolded ASP.NET Core Identity](https://learn.microsoft.com/en-us/aspnet/core/security/authentication/scaffold-identity) user with most of the rest of the scaffolding removed. The app doesn't use role-based access control as you might expect for a simple app; as mentioned earlier, probably a bit of overkill for the level of complexity of this app at the moment, but I find that claims-based access control is often a lot easier to work with down the road as an app gets more complex, and it can be tough to convert to using it later (a pain I have experienced personally). And I think the overhead isn't too bad, myself.

### Security (HTTP Headers)

All responses have a [Content-Security-Policy](https://developer.mozilla.org/en-US/docs/Web/HTTP/Guides/CSP) which only allows scripts to be loaded from the app (or one inline script, allowed by its hash). [X-Content-Type-Options](https://developer.mozilla.org/en-US/docs/Web/HTTP/Reference/Headers/X-Content-Type-Options), [X-Frame-Options](https://developer.mozilla.org/en-US/docs/Web/HTTP/Reference/Headers/X-Frame-Options), [Referrer-Policy](https://developer.mozilla.org/en-US/docs/Web/HTTP/Reference/Headers/Referrer-Policy), [Cross-Origin-Opener-Policy](https://developer.mozilla.org/en-US/docs/Web/HTTP/Reference/Headers/Cross-Origin-Opener-Policy), and [Permissions-Policy](https://developer.mozilla.org/en-US/docs/Web/HTTP/Guides/Permissions_Policy) are also used. CORS is not used, since there is no cross-site traffic (the backend and frontend are served by the same origin, of course, due to containerized deployment to a single container discussed earlier). Requests with an unknown Host header are rejected by the server.

### Logging

Logs are handled using [Serilog](https://serilog.net/) for structured logging. I would have liked to use Seq's structured logging, but unfortunately, [Seq does not support Azure Container Apps](https://datalust.co/docs/using-azure-websites-or-app-service).

### Testing

Backend unit testing is done using [xUnit.net](https://xunit.net/?tabs=cs) with HTTP mocks provided via [Moq](https://github.com/devlooped/moq). Ad-hoc API testing is done using [Scalar](https://scalar.com/), since [SwaggerUI / Swashbuckle was removed by default in .NET 9](https://github.com/dotnet/aspnetcore/issues/54599). As [Microsoft recommends](https://learn.microsoft.com/en-us/ef/core/testing/testing-with-the-database), end-to-end testing is done on the backend using an actual SQL Server database. Code coverage is handled on the backend using [Coverlet.MTP](https://www.nuget.org/packages/coverlet.MTP) and reported in PRs with [CodeCoverageSummary](https://github.com/irongut/CodeCoverageSummary/tree/v1.3.0/). The tests have a large amount of mock data generated by me by hand (later augmented some by AI), and the tests can run against that mock data or live data, as desired.

### Linting

Backend linting is done by the .NET SDK's built-in analyzers on each build: the recommended quality and style rules, and all security rules. All warnings are now errors, including in Docker and in CI. Formatting is checked in CI via `dotnet format --verify-no-changes`. This is configured via Directory.Build.props and .editorconfig .

### Data Sources

This app displays info from the following sources:

- [IMDB](https://www.imdb.com/): Movie, TV, and people info
- [TMDB](https://www.themoviedb.org/): Movie, TV, and people info, and also watch provider information via [JustWatch](https://www.justwatch.com/)
- [OMDB](https://www.omdbapi.com/): Movie and TV info
- [Wikipedia](https://www.wikipedia.org/): Links to the Wikipedia pages for movies, people, and TV series; also used for the plot and the Rotten Tomatoes' critics consensus for movies
- [Wikidata](https://www.wikidata.org/wiki/Wikidata:Main_Page): Aspect ratios for movies and TV, and for Wikipedia links to movies, TV series, and people (done by IMDB ID)
- [DLu/oscar_data](https://github.com/DLu/oscar_data): Every Academy Award nomination and win, for the Oscars sections of movies and people, and also for the Oscars By Year page (cached but refreshed weekly)
- [U.S. Bureau of Labor Statistics](https://www.bls.gov/cpi/): The [seasonally-adjusted Consumer Price Index](https://data.bls.gov/timeseries/CUSR0000SA0?years_option=all_years) (for values from 1947 onward) and the [not-seasonally-adjusted Consumer Price Index](https://data.bls.gov/timeseries/CUUR0000SA0?years_option=all_years) (for values from Jan 1913 to Dec 1946, inclusive), which adjust movie budgets and revenues for inflation (cached but updated weekly)

## Architecture: Frontend

### Framework

The frontend framework is [React](https://react.dev/), and the app is written using Typescript in TSX files. It was [created using a basic template with Vite](https://vite.dev/guide/#scaffolding-your-first-vite-project) (version 7.3.1 to start, later updated to Vite 8.4.1) by running "npm create vite@latest", selecting "React" as the framework, and "Typescript" as the variant. Most of the UI was created using AI, as mentioned at the beginning of this document.

### Mobile

There is no mobile app, but the webapp has a [manifest.json](https://developer.mozilla.org/en-US/docs/Mozilla/Add-ons/WebExtensions/manifest.json) file to officially support iOS' [Add To Home Screen](https://support.apple.com/guide/shortcuts/add-a-shortcut-to-the-home-screen-apd735880972/ios) and other uses.

### Testing

Frontend unit/component/integration tests are done using [Vitest](https://vitest.dev/) as the test runner, [React Testing Library](https://testing-library.com/) and [@testing-library/jest-dom](https://github.com/testing-library/jest-dom) for the tests themselves, and [MSW](https://mswjs.io/) to mock the HTTP calls. End-to-end tests are done on the frontend using [Playwright](https://playwright.dev/), with toggleable mocked HTTP calls using [mswjs/playwright](https://github.com/mswjs/playwright), and environment variables for end-to-end testing provided by [dotenv](https://github.com/motdotla/dotenv). (Yes, I am aware that, when using MSW, it's not a true end-to-end test.) Property-based fuzzing tests are done using [fast-check](https://fast-check.dev/) for many functions that handle text from outside the app. Code coverage is handled on the frontend with [@vitest/coverage-v8](https://vitest.dev/guide/coverage) and reported in PRs with [vitest-coverage-report](https://github.com/marketplace/actions/vitest-coverage-report).

I also do a lot of ad-hoc API tests myself; the project has a full suite of [Bruno](https://www.usebruno.com/) calls and environments for both its own APIs and all of the APIs it calls. And I do some ad-hoc UI tests myself, of course.

### Handling Web Requests

In a local dev environment, Vite handles all requests (for fast reloading / debugging), and proxies the API requests to the [ASP.Net Core Kestrel](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/servers/kestrel) server. [The proxy is configured using vite.config.ts](https://vite.dev/config/server-options#server-proxy). Outside of local development, the React files are copied to wwwroot (via a custom build step in the MovieInfoBackend.csproj file that runs when doing a "dotnet publish") and are therefore served statically, so in dev and stage and prod, ASP.Net Core handles all the requests statically instead. All traffic is over HTTPS using [free Azure managed certificates](https://learn.microsoft.com/en-us/azure/container-apps/custom-domains-managed-certificates) and [fly.io's automatically provided certificate](https://fly.io/blog/always-be-connecting-with-https/) that are renewed automatically by both platforms. HTTP is redirected to HTTPS [in the app](https://learn.microsoft.com/en-us/aspnet/core/security/enforcing-ssl?tabs=visual-studio#https-redirection-middleware-usehttpsredirection) (and the app also sends [an HSTS header](https://learn.microsoft.com/en-us/aspnet/core/security/enforcing-ssl?tabs=visual-studio#http-strict-transport-security-hsts-protocol) so browsers only use HTTPS), even though the app's configuration in Fly.io and Azure currently never allows direct HTTP links, as a second form of defense just in case. Routing is handled using [React Router](https://www.npmjs.com/package/react-router-dom).

### CSS

The CSS and presentation is fairly basic (and does not use Tailwind), and was determined mostly by AI. It uses [Flexbox](https://developer.mozilla.org/en-US/docs/Learn_web_development/Core/CSS_layout/Flexbox) to display the search cards and extended data. Media queries are used to render the UI as mainly vertical (mobile) or mainly horizontal (desktop). The app supports light / dark mode, with the app respecting the user's OS setting by default.

### Accessibility

The app was checked for accessibility (using AI) with [axe-core](https://github.com/dequelabs/axe-core), [Google Lighthouse](https://developer.chrome.com/docs/lighthouse), and [Pa11y](https://pa11y.org/). Many changes were made to the app as a result (also by AI, but reviewed by me), and the app currently gets 100 for Accessibility on Lighthouse.

### Linting / Formatting

Linting is performed by [Oxlint](https://oxc.rs/docs/guide/usage/linter.html) and also has type-aware rules, and formatting is performed by [Oxfmt](https://oxc.rs/docs/guide/usage/formatter.html). The project used to use Prettier and ESLint, but switching these dependencies saved about five seconds on every lint / format run currently.

## Architecture: Environments

The app has four environments: local, dev, stage, and prod. Local is run on my local machine and features hot-reloading on both the backend and frontend. Dev is automatically built (as a Docker container) and deployed to fly.io after a PR is merged. (The fly.io version has its own Azure SQL Server database, too.) Stage and prod reuse the built container from fly.io, but are released semi-manually by me as separate Azure Container Apps with their own Azure SQL Server databases. ("Semi-manually" means I click a button to run the GitHub Actions Workflow to either deploy to stage (by promoting the dev image) or to prod (by promoting the stage image).) The container used for dev, stage, and prod can also be run locally if required.

<details>
  <summary><b>Show diagram</b></summary>

```mermaid
---
config:
  layout: dagre
---
flowchart TB
    pr["<b>Pull request</b><br/>opened or updated"]
    tests["<b>GitHub Actions: tests</b><br/>• xUnit (backend)<br/>• Vitest + React Testing Library (frontend)<br/>• Linting and security scans<br/>• After running tests: code coverage report, on PR and on merge"]
    build["<b>GitHub Actions: build</b><br/>Multi-platform Docker image:<br/>linux/amd64 + linux/arm64"]
    flyreg[("<b>Fly.io registry</b><br/>dev image")]
    hubstage[("<b>Docker Hub</b><br/>stage image")]
    hubprod[("<b>Docker Hub</b><br/>prod image")]
    dev["<b>dev</b><br/>Fly.io<br/>+ separate Azure SQL db"]
    stage["<b>stage</b><br/>Azure Container App<br/>+ separate Azure SQL db"]
    prod["<b>prod</b><br/>Azure Container App<br/>+ separate Azure SQL db"]
    e2e["<b>GitHub Actions: end-to-end tests</b><br/>Playwright, run against dev<br/>(mock data, then real data)"]
    e2emock["<b>GitHub Actions: end-to-end tests</b><br/>Playwright, mock data only, run against a dev server started in this job"]

    pr --> tests
    pr --> e2emock
    pr -- "merged to main" --> build
    build -- "push" --> flyreg
    flyreg -- "automatic deploy" --> dev
    dev --> e2e
    flyreg -- "manual: promote<br/>dev image" --> hubstage
    hubstage -- "deploy" --> stage
    hubstage -- "manual: promote<br/>stage image" --> hubprod
    hubprod -- "deploy" --> prod
```

</details>

## Architecture: CI/CD

CI/CD is performed at the PR level. All unit / integration tests (backend and frontend) are checked when a PR is created or merged, along with end-to-end tests on mock data running on a dev server started by those triggers. Linters and security scans (described later) run at these same times. Dockerfile changes trigger building of the image, running the container, and checking to make sure it responds to its own health check. As mentioned earlier, when the PR is merged, the app is automatically built and deployed to my dev environment in Fly.io (using Fly.io's [private Docker registry](https://fly.io/docs/blueprints/using-the-fly-docker-registry/)) and all end-to-end tests are run on that Fly.io site. All of this is accomplished via [GitHub Actions](https://github.com/features/actions), which have their workflows linted using [actionlint](https://github.com/rhysd/actionlint) and [zizmor](https://github.com/zizmorcore/zizmor) (pedantic). Dependencies are pinned by hash in many places: GitHub Actions, Docker base images, npm packages, and NuGet packages all have hashes. Security scans run weekly (also described below).

## Architecture: Security Scanning

[![OpenSSF Scorecard](https://api.securityscorecards.dev/projects/github.com/solamen2/movie-info/badge)](https://scorecard.dev/viewer/?uri=github.com/solamen2/movie-info) (click for breakdown, and note that any leftover issues should be either covered in time as more scans run, or aren't appropriate for a solo dev)

[![OpenSSF Best Practices](https://www.bestpractices.dev/projects/18124/badge)](https://www.bestpractices.dev/projects/18124)

This project is scanned for security risks using [OpenSSF Scorecard](https://openssf.org/projects/scorecard/) via GitHub's [scorecard-action](https://github.com/ossf/scorecard-action). Secrets detection is performed via [gitleaks](https://github.com/gitleaks/gitleaks) locally and in CI/CD. [GitHub's secret scanning](https://docs.github.com/en/code-security/secret-scanning/introduction/about-secret-scanning) is also turned on along with [push protection](https://docs.github.com/en/code-security/secret-scanning/introduction/about-push-protection), so pushes containing recognized secrets are rejected before making it to the repo. [Dependabot](https://github.com/dependabot) is run weekly with a 7-day cooldown. On every PR, "npm audit" is run to check for frontend vulnerabilities, "dotnet list" is run to check for backend vulnerabilities, and [GitHub's dependency review](https://docs.github.com/en/code-security/concepts/supply-chain-security/dependency-review) flags any newly-added dependency vulnerabilities. [CodeQL](https://codeql.github.com/) analyzes C#, TypeScript, and GitHub Actions. [trivy](https://trivy.dev/) checks for known vulnerabilities, secrets, misconfiguration in the Dockerfile, and builds and scans the Docker image for vulnerabilities.

## Architecture: Project Linting

[hadolint](https://github.com/hadolint/hadolint) runs on the Dockerfile, [vale](https://vale.sh/) and [markdownlint](https://github.com/davidanson/markdownlint) run on Markdown files, [ls-lint](https://ls-lint.org/) runs on file and directory names, and [yamllint](https://yamllint.readthedocs.io/en/stable/) (strict) runs on YAML files. All of these linters (along with gitleaks, actionlint, and zizmor, mentioned earlier) run locally before each commit via [pre-commit](https://pre-commit.com/), and again on every PR.
