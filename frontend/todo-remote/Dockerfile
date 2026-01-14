FROM node:18-alpine as build

WORKDIR /app
COPY package.json package-lock.json ./
RUN npm install
COPY . .
RUN npm run build

FROM nginx:alpine
# Create directory to match the base path
RUN mkdir -p /usr/share/nginx/html/todo-remote
COPY --from=build /app/dist /usr/share/nginx/html/todo-remote
EXPOSE 80
CMD ["nginx", "-g", "daemon off;"]
