.PHONY: help cert up down logs status clean

help:
	@echo "Available commands:"
	@echo "  make cert     - Generate SSL certificate"
	@echo "  make up       - Start all services"
	@echo "  make down     - Stop all services"
	@echo "  make logs     - View logs"
	@echo "  make status   - Check service status"
	@echo "  make clean    - Remove everything"

cert:
	@cd StorageService && dotnet dev-certs https -ep cert.pfx -p YourPasswordHere --trust
	@echo "✓ Certificate created"

up:
	@docker compose up -d --build
	@echo "✓ Services started"
	@docker compose ps

down:
	@docker compose down
	@echo "✓ Services stopped"

status:
	@docker compose ps
	@echo ""
	@curl -s http://localhost:5257/health && echo " - AppService: OK" || echo " - AppService: FAIL"
	@curl -k -s https://localhost:5246/health && echo " - StorageService: OK" || echo " - StorageService: FAIL"

clean:
	@docker compose down -v
	@echo "✓ Everything removed"