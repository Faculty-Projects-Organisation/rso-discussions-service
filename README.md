# Discussion Microservice in ASP.NET Core 10 LTS [Cloud computing @ FRI UL]

![Build Status](https://img.shields.io/badge/Build-Passing-brightgreen)

A microservice dedicated to handling discussion CRUD operations for the advertisement web app "Oglasnik" which serves as the project for the course cloud computing.

## .NET 10 migration PoC

Use the stable .NET SDK 10.0.116 or a later .NET 10 feature band (including 10.0.405), as defined in `RSODiscussionMicroServiceAPI/global.json`. Locked restore, Release build and all ten isolated tests passed on Windows with SDK 10.0.116/runtime 10.0.16; direct/transitive NuGet audit found no vulnerable packages in the three solution projects. All active projects now target .NET 10 LTS, with centrally managed NuGet versions and committed lockfiles. The original source already had a Core/API split, so it remains intact:

```text
RSODiscussionMicroServiceAPI/
├── Directory.Packages.props       # package versions, lock/audit settings
├── global.json                    # SDK version
├── RSO.Core/                      # models, BL, repositories, config, health
├── RSODiscussionMicroServiceAPI/   # GraphQL, Carter, Program, Dockerfile
│   └── Http/                      # local GraphQL examples
└── RSO.Discussion.Tests/           # isolated HTTP and logic regression tests
    ├── Endpoints/
    └── Logic/
```

The API originally built a host but never invoked `app.Run()`. This PoC starts the configured middleware/endpoint pipeline; it also registers authentication services required by `UseAuthentication`, without introducing a default scheme or new authorization policies. `Query.hello` at `/graphql` is the only previously registered GraphQL field. Commented-out Carter routes and the unregistered discussion resolver are **not** activated by this migration. Existing model, repository and business logic contracts remain unchanged; no schema migration is generated. Unused legacy RestSharp, LazyCache, JWT and OpenAPI package references were removed (there are no active callers of them); the remaining GraphQL, JSON and PostgreSQL libraries are upgraded.

### Build and verify

```sh
cd RSODiscussionMicroServiceAPI
dotnet restore RSODiscussionMicroServiceAPI.sln --locked-mode -m:1
dotnet build RSODiscussionMicroServiceAPI.sln -c Release --no-restore -m:1
dotnet test --project RSO.Discussion.Tests/RSO.Discussion.Tests.csproj -c Release --no-build --no-restore
dotnet package list --project RSO.Core/RSO.Core.csproj --vulnerable --include-transitive --no-restore
dotnet package list --project RSODiscussionMicroServiceAPI/RSODiscussionMicroServiceAPI.csproj --vulnerable --include-transitive --no-restore
dotnet package list --project RSO.Discussion.Tests/RSO.Discussion.Tests.csproj --vulnerable --include-transitive --no-restore
dotnet publish RSODiscussionMicroServiceAPI/RSODiscussionMicroServiceAPI.csproj -c Release --no-restore -m:1
```

If the Microsoft.Testing.Platform CLI named-pipe transport is unavailable in a restricted environment, the xUnit v3 executable can run directly after build:

```sh
dotnet RSO.Discussion.Tests/bin/Release/net10.0/RSO.Discussion.Tests.dll
```

For a local-only, no-database hello check, use a throwaway unreachable loopback connection string rather than any tracked development configuration. On Bash:

```sh
ASPNETCORE_ENVIRONMENT=Testing ConnectionStrings__DiscussionServicesRSOdB='Host=127.0.0.1;Port=1;Database=placeholder;Username=placeholder;Password=placeholder' dotnet run --project RSODiscussionMicroServiceAPI --no-launch-profile --urls http://127.0.0.1:5000
```

On PowerShell, set the corresponding `$env:ASPNETCORE_ENVIRONMENT` and `$env:ConnectionStrings__DiscussionServicesRSOdB` first. The `.http` examples target this local server. A Release publish and actual localhost `POST /graphql` returned HTTP 200 with `{"data":{"hello":"Hello World!"}}` on SDK 10.0.405/runtime 10.0.16. All ten regression tests passed via the direct xUnit runner (the cloud blocked the CLI named-pipe transport). The clean build retains 26 existing source warnings and no errors. Database CRUD logic is tested with fake repositories, not a live PostgreSQL server. The legacy development configuration includes a connection string that may contain sensitive credentials: review and rotate if real; never reuse it or commit real secrets. The historical workflow deploying `main` is kept unchanged; the new verification workflow only builds/tests, never pushes an image.

Docker base images use `aspnet:10.0` and `sdk:10.0`, preserve port 80 explicitly (modern images otherwise default to 8080), and restore in locked mode. Confirm actual Docker and PostgreSQL integration before deployment. No real external service is contacted by the regression suite.

## Contributors
- [Aleksander Kovač](https://github.com/shanji97)
- [Urbanus98](https://github.com/urbanus98)

## Docker
[![Docker Hub](https://img.shields.io/badge/Build-Passing-brightgreen)](https://hub.docker.com/r/muchacho3alex/rsouserservice/tags)

## Related Repositories of microservices
 [![rso-user-service](https://img.shields.io/badge/GitHub-rso--ad--service-blue)](https://github.com/Faculty-Projects-Organisation/rso-user-service)
 [![rso-ad-service](https://img.shields.io/badge/GitHub-rso--ad--service-blue)](https://github.com/Faculty-Projects-Organisation/rso-ad-service)
 [![rso-discussions-service](https://img.shields.io/badge/GitHub-rso--discussions--service-blue)](https://github.com/Faculty-Projects-Organisation/rso-discussions-service)
[![rso-transaction-service](https://img.shields.io/badge/GitHub-rso--transaction--service-blue)](https://github.com/Faculty-Projects-Organisation/rso-transaction-service)
[![kubernetes](https://img.shields.io/badge/GitHub-kubernetes-blue)](https://github.com/Faculty-Projects-Organisation/kubernetes)

## Exercises
For detailed explanations of each exercise that culminated in this project, refer to the [Exercises.md](Exercises.md) file.

## LinkedIn
[![LinkedIn](https://img.shields.io/badge/LinkedIn-Profile-blue)](https://www.linkedin.com/in/aleksander-kova%C4%8D-0662a8156/)
