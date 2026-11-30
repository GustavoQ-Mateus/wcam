FROM mcr.microsoft.com/playwright:v1.64.1-noble
RUN mkdir -p /app/web && chown -R pwuser:pwuser /app
WORKDIR /app/web
USER pwuser
COPY --chown=pwuser:pwuser web/package.json web/package-lock.json ./
RUN npm ci
COPY --chown=pwuser:pwuser locales /app/locales
COPY --chown=pwuser:pwuser web ./
CMD ["npx", "playwright", "test"]
