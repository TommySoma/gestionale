#!/usr/bin/env bash
# Backup completo del gestionale: database e documenti caricati, in un unico archivio.
#
#   deploy/backup/backup.sh [-f file-compose] [cartella-di-destinazione]
#
# Predefiniti: deploy/docker-compose.yml e la cartella corrente. Database e API devono
# essere avviati con quel file. Serve solo Docker sul computer: pg_dump, tar e gpg girano
# nei container.
#
# Con la variabile GESTIONALE_BACKUP_PASSPHRASE l'archivio è cifrato con gpg (AES-256):
# va sempre impostata per le copie che lasciano il server. Senza la passphrase il
# backup cifrato non si ripristina: conservala separata dalle copie.
#
# L'archivio contiene:
#   database.dump      pg_dump in formato custom, come superutente: tutte le aziende
#   documenti.tar.gz   i file caricati (foto, PDF, copie firmate)
#   info.txt           data, ultima migrazione applicata, versione di PostgreSQL
#   SHA256SUMS         somme di controllo verificate dal ripristino
set -euo pipefail
export MSYS_NO_PATHCONV=1 # Git Bash su Windows: non tradurre i percorsi dei container.

radice="$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)"
compose="$radice/deploy/docker-compose.yml"
if [[ "${1:-}" == "-f" ]]; then
    compose="$2"
    shift 2
fi
destinazione="${1:-.}"
mkdir -p "$destinazione"

# Su Windows (Git Bash) docker vuole il percorso nella forma C:/...
if command -v cygpath > /dev/null; then compose="$(cygpath -m "$compose")"; fi
dc() { docker compose -f "$compose" "$@"; }

lavoro="$(mktemp -d)"
trap 'rm -rf "$lavoro"' EXIT

momento="$(date +%Y%m%d-%H%M%S)"
echo "Backup del database..."
dc exec -T db pg_dump -U postgres --format=custom --compress=6 gestionale > "$lavoro/database.dump"

# I documenti dopo il database: i file non si cancellano mai (eliminazione logica),
# quindi ogni file citato dal dump è già sul disco.
echo "Backup dei documenti..."
dc run --rm --no-deps -T --entrypoint tar api -C /dati/documenti -czf - . > "$lavoro/documenti.tar.gz"

{
    echo "creato_il=$momento"
    echo "ultima_migrazione=$(dc exec -T db psql -U postgres -d gestionale -At -c \
        "SELECT max(scriptname) FROM public.migrazioni_applicate")"
    echo "postgres=$(dc exec -T db psql -U postgres -At -c 'SHOW server_version')"
} > "$lavoro/info.txt"

(cd "$lavoro" && sha256sum database.dump documenti.tar.gz info.txt > SHA256SUMS)

nome="$destinazione/gestionale-backup-$momento.tar"
if [[ -n "${GESTIONALE_BACKUP_PASSPHRASE:-}" ]]; then
    nome="$nome.gpg"
    # La passphrase arriva a gpg da un descrittore, non dalla riga di comando.
    tar -C "$lavoro" -cf - . | dc exec -T -e GESTIONALE_BACKUP_PASSPHRASE db sh -c \
        'gpg --batch --quiet --homedir /tmp --pinentry-mode loopback --symmetric --cipher-algo AES256 \
             --passphrase-fd 3 -o - 3<<FINE
$GESTIONALE_BACKUP_PASSPHRASE
FINE' > "$nome"
else
    echo "ATTENZIONE: backup non cifrato. Imposta GESTIONALE_BACKUP_PASSPHRASE per le copie esterne." >&2
    tar -C "$lavoro" -cf "$nome" .
fi

echo "Backup creato: $nome"
