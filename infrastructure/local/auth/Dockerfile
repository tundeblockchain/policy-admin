FROM node:24.14.0-bookworm-slim
WORKDIR /opt/emulator
COPY package.json package-lock.json ./
RUN npm ci --ignore-scripts --no-audit --no-fund \
    && chown node:node /opt/emulator
COPY firebase.json fixtures.mjs ./
RUN sed -i 's/127.0.0.1/0.0.0.0/' firebase.json
USER node
ENV CI=true
CMD ["node", "fixtures.mjs", "start"]
