package com.starion.forge.keycloak;

import org.keycloak.Config;
import org.keycloak.events.EventListenerProvider;
import org.keycloak.events.EventListenerProviderFactory;
import org.keycloak.models.KeycloakSession;
import org.keycloak.models.KeycloakSessionFactory;

/**
 * Registers the {@link EmailUpdatedEventListener} with Keycloak so it can be enabled in the realm's
 * {@code eventsListeners} configuration.
 */
public class EmailUpdatedEventListenerFactory implements EventListenerProviderFactory {

    /**
     * Singleton instance of the event listener.
     */
    private static final EmailUpdatedEventListener LISTENER = new EmailUpdatedEventListener();

    /**
     * Gets the unique provider identifier matching {@link EmailUpdatedEventListener#ID}.
     *
     * @return The provider identifier.
     */
    @Override
    public String getId() {
        return EmailUpdatedEventListener.ID;
    }

    /**
     * Returns the event listener instance for the current Keycloak session.
     *
     * @param session The current Keycloak session.
     * @return The {@link EventListenerProvider} instance.
     */
    @Override
    public EventListenerProvider create(KeycloakSession session) {
        return LISTENER;
    }

    /**
     * Initializes the event listener factory with configuration parameters.
     *
     * @param config The configuration scope.
     */
    @Override
    public void init(Config.Scope config) {
    }

    /**
     * Performs post-initialization tasks once the session factory has been created.
     *
     * @param factory The Keycloak session factory.
     */
    @Override
    public void postInit(KeycloakSessionFactory factory) {
    }

    /**
     * Closes resources associated with the event listener factory when shutting down.
     */
    @Override
    public void close() {
    }
}
