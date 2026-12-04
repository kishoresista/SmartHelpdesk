# Smart Helpdesk (.NET 10, React, AI)

Run locally:

    cd src/Helpdesk.Api
    dotnet user-secrets init
    dotnet user-secrets set "Security:ApiKey" "dev-key"
    dotnet run --urls http://localhost:5080

In a second terminal:

    cd web && npm install && npm run dev

Without `Ai:ApiKey`, tickets are classified by rules.
