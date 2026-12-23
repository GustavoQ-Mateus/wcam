FROM mcr.microsoft.com/playwright:v1.64.1-noble
RUN apt-get update && apt-get upgrade --yes && rm -rf /var/lib/apt/lists/*
RUN mkdir -p /app/web && chown -R pwuser:pwuser /app
WORKDIR /app/web
USER pwuser
COPY --chown=pwuser:pwuser web/package.json web/package-lock.json ./
RUN npm ci
USER root
RUN rm -rf /usr/lib/node_modules/npm /usr/bin/npm /usr/bin/npx
USER pwuser
COPY --chown=pwuser:pwuser locales /app/locales
COPY --chown=pwuser:pwuser web ./
CMD ["node_modules/.bin/playwright", "test"]
