ARG GH_VERSION=10.2

# Stage 1: Download the pre-built GraphHopper web JAR from Maven Central
FROM eclipse-temurin:17-jre-jammy AS downloader
ARG GH_VERSION

RUN apt-get update && \
    apt-get install -y --no-install-recommends curl ca-certificates && \
    rm -rf /var/lib/apt/lists/*

RUN curl -fSL --retry 5 --retry-all-errors \
        "https://repo1.maven.org/maven2/com/graphhopper/graphhopper-web/${GH_VERSION}/graphhopper-web-${GH_VERSION}.jar" \
        -o /tmp/graphhopper-web.jar && \
    curl -fSL --retry 5 --retry-all-errors \
        "https://repo1.maven.org/maven2/com/graphhopper/graphhopper-web/${GH_VERSION}/graphhopper-web-${GH_VERSION}.jar.sha1" \
        -o /tmp/graphhopper-web.jar.sha1 && \
    echo "$(awk '{print $1}' /tmp/graphhopper-web.jar.sha1)  /tmp/graphhopper-web.jar" | sha1sum -c -

# Stage 2: Engine image (JAR + config + custom models, without the graph).
# This is the default target: `docker build graphhopper` and the compose files use it.
# The published image adds the pre-built graph on top (see Dockerfile.graph).
FROM eclipse-temurin:17-jre-jammy
COPY --from=downloader /tmp/graphhopper-web.jar /graphhopper-web.jar
COPY config.yml /config.yml
COPY custom_models/ /data/custom_models/

# SerialGC is forced on purpose: with a small heap the JVM would pick G1 as soon as
# the container limit exceeds ~1.8 GB, and G1 runs out of memory at -Xmx1024m.
ENV JAVA_OPTS="-Xmx1024m -XX:+UseSerialGC"

# No VOLUME on /data: an anonymous volume would hide the graph embedded in the image.
WORKDIR /data

EXPOSE 8989

ENTRYPOINT ["sh", "-c", "exec java $JAVA_OPTS -jar /graphhopper-web.jar server \"$@\"", "--"]
CMD ["/config.yml"]
