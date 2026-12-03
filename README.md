# View Request Headers (.NET)

An ASP.NET Core version of `vrh-PHP` that displays request metadata, headers, and
POST content.

The response format follows content negotiation:

- Requests accepting `text/html` receive a browser-friendly HTML page.
- All other requests receive ANSI-colored plain text suitable for a terminal.

## Run locally

```sh
dotnet run
```

Then open <http://localhost:5296>, or send a request from a terminal:

```sh
curl -H 'X-Demo: hello' http://localhost:5296/example?value=1
curl -H 'Accept: text/html' http://localhost:5296
curl -X POST -H 'Content-Type: application/json' -d '{"hello":"world"}' http://localhost:5296
```

Add response headers with repeated, URL-encoded `header=Name:Value` query
parameters:

```sh
curl -iG http://localhost:5296 \
  --data-urlencode 'header=X-Azure-Key:5' \
  --data-urlencode 'header=X-Azure-Value:helloworld'
```

Malformed headers and server-managed headers such as `Content-Length`,
`Transfer-Encoding`, `Cache-Control`, and `X-App` return HTTP 400. A request can
add up to 50 headers; header names are limited to 256 characters and values to
4096 characters.

## Caching endpoint

Requests to `/cache` return a response that shared and private caches may store
for one hour:

```http
Cache-Control: public, max-age=3600
```

All other paths continue to return:

```http
Cache-Control: no-store, no-cache, max-age=0
```

## Run with Docker

```sh
docker build -t vrh-dotnet .
docker run --rm -p 8080:8080 vrh-dotnet
```

The app reads the same optional environment variables as the PHP version:
`X_APP_NAME`, `WEBSITE_SITE_NAME`, and `WEBSITE_INSTANCE_ID`. Their values are
returned in the `X-App` response header.
