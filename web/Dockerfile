FROM node:24-slim
RUN mkdir -p /app/web && chown -R node:node /app
WORKDIR /app/web
USER node
COPY --chown=node:node web/package.json web/package-lock.json ./
RUN npm ci
COPY --chown=node:node locales /app/locales
COPY --chown=node:node web ./
EXPOSE 5173
CMD ["npm", "run", "dev", "--", "--host", "0.0.0.0"]
