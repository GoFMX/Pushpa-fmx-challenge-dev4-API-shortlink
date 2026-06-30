# Objective

Build a URL shortening service in C# using .NET. The service should encode long URLs into short URLs and decode them back to their original form.

ShortLink is a URL shortening service. You send a URL such as:

- https://www.example.com/some/long/path

and receive a short URL such as:

- http://short.est/GeAi9K

The service must be able to round-trip: given an original URL, produce a short URL, and given that short URL, return the original URL.

## Functional Requirements

Implement the following endpoints:

- POST /encode - accepts an original URL, returns a shortened URL
- POST /decode - accepts a shortened URL, returns the original URL
- GET /list - returns a paginated list of all shortened URLs

## Encoding behavior:

- The same input URL must always produce the same short URL
- The shortened URL's domain should be configurable
- Persistence is not required, but the design should make it straightforward to add later

## What We're Looking For

Build this as you would a production service. We'll be evaluating the result holistically including the API contract, the quality and confidence of the implementation, how errors and edge cases are handled, and whether someone could pick this up and run with it.

The API should be self-describing and suitable for client generation.

## Submission

Include a README with everything needed to run, test, and interact with the API. Assume the reviewer is a developer who has never seen this codebase.

Assume someone will be looking at your commit history. Push your changes to the master branch when complete.
