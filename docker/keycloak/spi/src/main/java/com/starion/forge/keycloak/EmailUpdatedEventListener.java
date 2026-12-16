package com.starion.forge.keycloak;

import java.util.Map;

import org.jboss.logging.Logger;
import org.keycloak.events.Details;
import org.keycloak.events.Event;
import org.keycloak.events.EventListenerProvider;
import org.keycloak.events.EventType;
import org.keycloak.events.admin.AdminEvent;
import org.keycloak.util.JsonSerialization;

/**
 * Listens for Keycloak {@link EventType#UPDATE_EMAIL} events and pushes the verified email address
 * to Forge through {@code PUT /api/v1/internal/accounts/{accountId}/email}. Failures are logged and never
 * block Keycloak's email update flow.
 */
public class EmailUpdatedEventListener implements EventListenerProvider {

    /**
     * The unique identifier of this event listener SPI.
     */
    public static final String ID = "forge-email-updated";

    /**
     * Logger instance for listener events.
     */
    private static final Logger LOGGER = Logger.getLogger(EmailUpdatedEventListener.class);

    /**
     * Shared client used to notify Forge of email updates.
     */
    private final ForgeApiClient forgeApiClient = new ForgeApiClient();

    /**
     * Handles user events and notifies Forge when a user completes an email update.
     *
     * @param event The user event emitted by Keycloak.
     */
    @Override
    public void onEvent(Event event) {
        if (event == null || event.getType() != EventType.UPDATE_EMAIL) {
            return;
        }

        var userId = event.getUserId();
        var details = event.getDetails();
        var updatedEmail = details != null ? details.get(Details.UPDATED_EMAIL) : null;

        if (userId == null || userId.isBlank() || updatedEmail == null || updatedEmail.isBlank()) {
            LOGGER.warn("Skipping UPDATE_EMAIL notification due to missing userId or updated_email detail");
            return;
        }

        try {
            var encodedUserId = ForgeApiClient.encodePathSegment(userId);
            var path = "/api/v1/internal/accounts/" + encodedUserId + "/email";
            var payload = JsonSerialization.writeValueAsString(Map.of("email", updatedEmail));
            var status = forgeApiClient.putJson(path, payload, LOGGER, "Failed to notify Forge of email update for user '" + userId + "'");

            if (status.isPresent() && (status.getAsInt() < 200 || status.getAsInt() >= 300)) {
                LOGGER.warnf("Forge answered %d when notifying email update for user '%s'", status.getAsInt(), userId);
            }
        } catch (Exception exception) {
            LOGGER.warnf(exception, "Failed to serialize email update payload for user '%s'", userId);
        }
    }

    /**
     * Ignores Keycloak administrator events.
     *
     * @param event                 The admin event emitted by Keycloak.
     * @param includeRepresentation Whether the event includes a JSON representation.
     */
    @Override
    public void onEvent(AdminEvent event, boolean includeRepresentation) {
    }

    /**
     * Releases resources associated with the event listener instance.
     */
    @Override
    public void close() {
    }
}
