FROM node:24-slim
RUN mkdir -p /app/web && chown -R node:node /app
WORKDIR /app/web
USER node
COPY --chown=node:node web/package.json web/package-lock.json ./
RUN npm ci
USER root
RUN rm -rf /usr/local/lib/node_modules/npm /usr/local/bin/npm /usr/local/bin/npx
USER node
COPY --chown=node:node locales /app/locales
COPY --chown=node:node web ./
EXPOSE 5173
CMD ["node_modules/.bin/vite", "--host", "0.0.0.0"]
