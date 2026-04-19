# Chat Request Flow Chart

This diagram shows the function-level call flow across files from user chat input to rendered response.

```mermaid
flowchart TD
    A[UI: sendMessage<br/>src/FindDoctor.Web/Pages/Index.cshtml] --> B[HTTP POST /api/chat<br/>Program.cs MapPost]
    B --> C[ChatEndpoint(request, agent, logger)<br/>src/FindDoctor.Web/Program.cs]
    C --> D[AgentOrchestrator.ProcessUserQueryAsync(query, userLat, userLon)<br/>src/FindDoctor.Web/Services/AgentOrchestrator.cs]

    D --> E{Extract filters}
    E -->|Primary| F[ExtractSearchFiltersAsync(userQuery)]
    E -->|OpenAI failure| G[BuildFallbackFilters(userQuery)]

    F --> H[NormalizeFilters(userQuery, filters)]
    G --> H

    H --> I{filters.SearchIsAmbiguous?}
    I -->|Yes| J[BuildClarifyingQuestion(filters)]
    J --> K[Return ChatSearchResponse<br/>RequiresClarification=true]

    I -->|No| L[ResolveEffectiveCoordinatesAsync(userQuery, filters, userLat, userLon)]

    L --> M[IsNearMeQuery(userQuery, filters.Location)]
    L --> N[TryExtractExplicitLocation(userQuery, filters.Location)]
    N --> O{Explicit location found?}
    O -->|Yes| P[AzureSearchService.ResolveCoordinatesFromLocationAsync(locationText)<br/>src/FindDoctor.Web/Services/AzureSearchService.cs]
    O -->|No| Q[Use browser coords if available]

    P --> R[HybridSearchAsync(filters, userQuery, effectiveLat, effectiveLon)<br/>src/FindDoctor.Web/Services/AzureSearchService.cs]
    Q --> R

    R --> S[BuildSearchOptions(filters, lat, lon)]
    R --> T[BuildSearchQuery(filters, tolerant=false)]
    R --> U[_searchClient.SearchAsync(query, options)]
    U --> V[IsRelevantConditionMatch(filters, doc)]
    V --> W[MapToDoctorModel(doc)]
    V --> X[CalculateDistance(lat/lon, docLat/lon)]
    V --> Y[CalculateRankingScore(relevance, lat/lon, docLat/lon)]

    R --> Z{No results and query != * ?}
    Z -->|Yes| AA[BuildSearchQuery(filters, tolerant=true)]
    AA --> AB[Retry _searchClient.SearchAsync]
    AB --> V
    Z -->|No| AC[Skip tolerant retry]

    W --> AD[Sort + Top 5<br/>with coords: distance asc, then ranking desc<br/>without coords: UH first, then ranking desc]
    X --> AD
    Y --> AD
    AC --> AD

    AD --> AE[Return List<DoctorSearchResult>]
    AE --> AF[FormatResultsMessage(results, filters)<br/>AgentOrchestrator]
    AF --> AG[Return ChatSearchResponse to ChatEndpoint]
    AG --> AH[HTTP JSON response /api/chat]
    AH --> AI[UI: addAssistantMessage(data)<br/>src/FindDoctor.Web/Pages/Index.cshtml]
    AI --> AJ[Doctor cards + summary rendered to user]

    K --> AH
```

## Notes

- Entry point for backend chat processing is `ChatEndpoint` in [src/FindDoctor.Web/Program.cs](src/FindDoctor.Web/Program.cs).
- Core orchestration is in `ProcessUserQueryAsync` in [src/FindDoctor.Web/Services/AgentOrchestrator.cs](src/FindDoctor.Web/Services/AgentOrchestrator.cs).
- Core search execution/ranking is in `HybridSearchAsync` in [src/FindDoctor.Web/Services/AzureSearchService.cs](src/FindDoctor.Web/Services/AzureSearchService.cs).
- Browser request and rendering are in [src/FindDoctor.Web/Pages/Index.cshtml](src/FindDoctor.Web/Pages/Index.cshtml).
