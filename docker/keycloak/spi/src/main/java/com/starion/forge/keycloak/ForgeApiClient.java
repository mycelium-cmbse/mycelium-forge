package com.starion.forge.keycloak;

import java.net.URI;
import java.net.URLEncoder;
import java.net.http.HttpClient;
import java.net.http.HttpRequest;
import java.net.http.HttpResponse;
import java.nio.charset.StandardCharsets;
import java.time.Duration;
import java.util.OptionalInt;
import java.util.function.UnaryOperator;

import org.jboss.logging.Logger;

/**
 * Shared HTTP client and configuration constants for Keycloak SPI providers that call back into Forge.
 */
final class ForgeApiClient {

    /**
     * Environment variable containing the Forge HTTP API base URL.
     */
    static final String BASE_URL_VARIABLE = "FORGE_SPI_BASE_URL";

    /**
     * Environment variable containing the shared API key for Forge API authentication.
     */
    static final String API_KEY_VARIABLE = "FORGE_SPI_API_KEY";

    /**
     * Request header name carrying the shared API key.
     */
    static final String API_KEY_HEADER = "X-Forge-Api-Key";

    /**
     * Request header name used to indicate the original HTTPS scheme behind internal routing.
     */
    static final String FORWARDED_PROTO_HEADER = "X-Forwarded-Proto";

    /**
     * HTTP connection and request timeout when calling Forge.
     */
    static final Duration TIMEOUT = Duration.ofSeconds(5);

    /**
     * HTTP client used to call internal Forge API endpoints.
     */
    private final HttpClient httpClient = HttpClient.newBuilder().connectTimeout(TIMEOUT).build();

    /**
     * Encodes a single URI path segment using UTF-8 percent-encoding with {@code %20} for spaces.
     *
     * @param value The raw path segment value.
     * @return The URL-encoded path segment.
     */
    static String encodePathSegment(String value) {
        return URLEncoder.encode(value, StandardCharsets.UTF_8).replace("+", "%20");
    }

    /**
     * Executes an authenticated HTTP GET request against the specified Forge relative path.
     *
     * @param relativePath The relative API path starting with {@code /}.
     * @param logger       The caller logger used to report configuration or transport errors.
     * @param errorContext The error message logged if the HTTP call fails.
     * @return The HTTP status code, or empty if configuration is missing or the request failed.
     */
    OptionalInt get(String relativePath, Logger logger, String errorContext) {
        return send(relativePath, HttpRequest.Builder::GET, logger, errorContext);
    }

    /**
     * Executes an authenticated HTTP PUT request with a JSON payload against the specified Forge relative path.
     *
     * @param relativePath The relative API path starting with {@code /}.
     * @param jsonBody     The serialized JSON payload.
     * @param logger       The caller logger used to report configuration or transport errors.
     * @param errorContext The error message logged if the HTTP call fails.
     * @return The HTTP status code, or empty if configuration is missing or the request failed.
     */
    OptionalInt putJson(String relativePath, String jsonBody, Logger logger, String errorContext) {
        return send(relativePath, builder -> configurePutJson(builder, jsonBody), logger, errorContext);
    }

    /**
     * Configures an HTTP PUT request with a UTF-8 JSON body.
     *
     * @param builder  The request builder to configure.
     * @param jsonBody The serialized JSON payload.
     * @return The configured request builder.
     */
    private static HttpRequest.Builder configurePutJson(HttpRequest.Builder builder, String jsonBody) {
        return builder
                .header("Content-Type", "application/json")
                .PUT(HttpRequest.BodyPublishers.ofString(jsonBody, StandardCharsets.UTF_8));
    }

    /**
     * Builds and executes an authenticated HTTP request to Forge using shared environment settings and headers.
     *
     * @param relativePath The relative API path starting with {@code /}.
     * @param configure    Configures the HTTP method and optional body on the request builder.
     * @param logger       The caller logger used to report configuration or transport errors.
     * @param errorContext The error message logged if the HTTP call fails.
     * @return The HTTP status code, or empty if configuration is missing or the request failed.
     */
    private OptionalInt send(String relativePath, UnaryOperator<HttpRequest.Builder> configure, Logger logger, String errorContext) {
        var baseUrl = System.getenv(BASE_URL_VARIABLE);
        var apiKey = System.getenv(API_KEY_VARIABLE);

        if (baseUrl == null || baseUrl.isBlank() || apiKey == null || apiKey.isBlank()) {
            logger.errorf("%s and %s must be set to communicate with Forge", BASE_URL_VARIABLE, API_KEY_VARIABLE);
            return OptionalInt.empty();
        }

        try {
            var uri = URI.create(baseUrl.replaceAll("/+$", "") + relativePath);

            // Tells Forge's ForwardedHeadersMiddleware the internal request is secure so UseHttpsRedirection does not issue a 307.
            var builder = HttpRequest.newBuilder(uri)
                    .header(API_KEY_HEADER, apiKey)
                    .header(FORWARDED_PROTO_HEADER, "https")
                    .timeout(TIMEOUT);

            var request = configure.apply(builder).build();
            var status = httpClient.send(request, HttpResponse.BodyHandlers.discarding()).statusCode();

            return OptionalInt.of(status);
        } catch (InterruptedException exception) {
            Thread.currentThread().interrupt();
            logger.error(errorContext, exception);
            return OptionalInt.empty();
        } catch (Exception exception) {
            logger.error(errorContext, exception);
            return OptionalInt.empty();
        }
    }
}
