# ModAsistani

> **Status:** Active Development — v1.0 functional prototype is complete. Ongoing work focuses on backend refactoring, security hardening, and expanded recommendation features.

ModAsistani is a full-stack web prototype built with **ASP.NET Core (.NET 8)** and **Vanilla JavaScript** that analyzes a user's current mood via the **Google Gemini API** and returns tailored entertainment recommendations (2 movies including at least 1 Turkish film, 1 video game, and 1 song).

## Architecture & Technical Highlights

* **RESTful Backend (`ASP.NET Core`):** Exposes a dedicated controller (`OneriController`) that manages prompt construction, external API communication, and response sanitization.
* **Resilient API Communication:** Implements a retry loop (up to 3 attempts with a 2-second backoff) to gracefully handle transient `503 Service Unavailable` responses from the upstream LLM endpoint.
* **Structured JSON Output:** Prompts `gemini-2.5-flash` to return a strict JSON schema and strips markdown code fences server-side before forwarding payloads to the client.
* **Zero-Framework Frontend:** Lightweight single-file client (`index.html`) featuring responsive CSS Grid cards, loading state management, keyboard submission (`Enter`), and one-click Google Search lookup per recommendation.
* **Configuration-Driven Secrets:** Reads `GeminiApiKey` through `IConfiguration` rather than hardcoding credentials in source files.

## API Reference

### Get Mood Recommendations
```http
POST /api/oneri
Content-Type: application/json
```

**Request Body**
```json
{
  "ruhHali": "Sınavlarım bitti, enerji patlaması yaşıyorum!"
}
```

**Response (`200 OK`)**
Returns a JSON object containing the serialized recommendation list under `sonuc`:
```json
{
  "sonuc": "{\"oneriler\":[{\"tur\":\"Film\",\"isim\":\"...\",\"emoji\":\"🎬\",\"neden\":\"...\"}]}"
}
```

## Getting Started

### Prerequisites
* [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
* A valid [Google Gemini API Key](https://aistudio.google.com/)

### Setup & Run
1. Clone the repository:
   ```bash
   git clone [https://github.com/ahmetcantomac-dev/ModAsistani.git](https://github.com/ahmetcantomac-dev/ModAsistani.git)
   cd ModAsistani
   ```
2. Configure your API key using .NET User Secrets (recommended) or `appsettings.json`:
   ```bash
   dotnet user-secrets init
   dotnet user-secrets set "GeminiApiKey" "YOUR_API_KEY_HERE"
   ```
3. Start the backend server:
   ```bash
   dotnet run
   ```
4. Open `index.html` in your browser *(default API target is `http://localhost:5133/api/oneri`)*.

## Roadmap (Planned Improvements)

- [x] Core ASP.NET Core API and Gemini 2.5 Flash integration (v1.0)
- [x] Retry handling for `503` upstream errors
- [x] Repository cleanup and `.gitignore` enforcement
- [ ] Migrate `HttpClient` instantiation to `IHttpClientFactory`
- [ ] Switch to native Gemini structured JSON output (`responseMimeType`) and strongly-typed DTOs
- [ ] Sanitize client-side DOM rendering (replace `innerHTML` interpolation with safe DOM nodes)
- [ ] Restrict CORS policy and serve frontend assets via ASP.NET Core static files
- [ ] Add Swagger / OpenAPI interactive documentation

## License
This project is currently under active development and maintained for educational and portfolio purposes.
