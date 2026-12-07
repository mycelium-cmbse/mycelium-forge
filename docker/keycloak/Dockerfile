# Forge's Keycloak (DD-20): one image for every environment. The realm, client, roles and theme are
# baked in so dev and prod can never drift; environments differ only through environment variables
# (see the ${...} placeholders in forge-realm.json). Build context: docker/keycloak.
FROM maven:3.9-eclipse-temurin-21@sha256:99e61abcff91a9b1333463bd8451fb18495d6eba9250ac66a338b518f8278320 AS spi
WORKDIR /build
COPY spi/pom.xml .
RUN mvn -q -B dependency:go-offline
COPY spi/src src
RUN mvn -q -B package -DskipTests

FROM quay.io/keycloak/keycloak:26.8.2@sha256:7e66a96e4739239070aeaf72e4c5decf0f7f682cfc725b9f7ea2b336eaba38b3

COPY --from=spi /build/target/forge-keycloak-spi.jar /opt/keycloak/providers/forge-keycloak-spi.jar
COPY themes/forge /opt/keycloak/themes/forge
COPY forge-realm.json /opt/keycloak/data/import/forge-realm.json

USER 1000

# Pre-build Keycloak's configuration into the image, so a production start with --optimized skips
# the build it would otherwise repeat on every start. These two are build-time options; they must
# match what the container is started with.
ENV KC_DB=postgres
ENV KC_HEALTH_ENABLED=true
RUN /opt/keycloak/bin/kc.sh build

ENTRYPOINT ["/opt/keycloak/bin/kc.sh"]
