.PHONY: docs
.PHONY: immichFrame.Web

dev:
	dotnet run --project ./ImmichFrame.WebApi

test-webapi:
	dotnet test ./ImmichFrame.WebApi.Tests/ImmichFrame.WebApi.Tests.csproj

test-core:
	dotnet test ./ImmichFrame.Core.Tests/ImmichFrame.Core.Tests.csproj

docs:
	npm --prefix docs run start

api:
	curl http://localhost:5217/swagger/v1/swagger.json -o ./openApi/swagger.json
	npm --prefix immichFrame.Web run api


docker-build-prod:
	docker buildx build --platform linux/amd64 --no-cache . --target final -t ghcr.io/immichframe/immichframe:latest --build-arg VERSION=1.0.0.0
	
docker-prod:
	docker compose -f ./docker/docker-compose.yml up --build -V --remove-orphans

docker-deploy:
	@test -n "$(REMOTE)" || (echo "Usage: make docker-deploy REMOTE=user@host COMPOSE=/path/to/docker-compose.yml"; exit 1)
	$(eval GIT_SHA := $(shell git rev-parse --short HEAD))
	docker buildx build --platform linux/amd64 --load \
		-t ghcr.io/w-floyd/immichframe:main \
		-t ghcr.io/w-floyd/immichframe:$(GIT_SHA) \
		--build-arg VERSION=0.0.0.0 .
	docker save ghcr.io/w-floyd/immichframe:main \
		| (command -v pigz >/dev/null 2>&1 && pigz || gzip) \
		| ssh $(REMOTE) "(command -v unpigz >/dev/null 2>&1 && unpigz || gunzip) | docker load \
			&& docker tag ghcr.io/w-floyd/immichframe:main ghcr.io/immichframe/immichframe:latest \
			&& docker tag ghcr.io/w-floyd/immichframe:main ghcr.io/w-floyd/immichframe-snapweb:latest \
			&& docker compose -f $(COMPOSE) up -d --pull never --force-recreate"

docker-prune:
	docker system prune -a
