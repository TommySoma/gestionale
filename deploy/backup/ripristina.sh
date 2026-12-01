#!/usr/bin/env bash
# Ripristina un backup creato da backup.sh su un database VUOTO.
#
#   deploy/backup/ripristina.sh [-f file-compose] archivio
#
# Passi, con il file compose del server (qui l'esempio della demo):
#   1. docker compose -f deploy/docker-compose.demo.yml down -v      (volumi nuovi e vuoti)
#   2. docker compose -f deploy/docker-compose.demo.yml up -d --wait db
#   3. deploy/backup/ripristina.sh -f deploy/docker-compose.demo.yml gestionale-backup-....tar[.gpg]
#   4. docker compose -f deploy/docker-compose.demo.yml up -d
#
# Le password dei ruoli del database non sono nel backup: vengono dal file .env del server,
# che va conservato a parte insieme alle chiavi dell'API. Senza la stessa
# Autenticazione__ChiaveCifraturaMfa i secondi fattori già configurati non si leggono più.
# Un archivio .gpg chiede la passphrase in GESTIONALE_BACKUP_PASSPHRASE.
set -euo pipefail
export MSYS_NO_PATHCONV=1

radice="$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)"
compose="$radice/deploy/docker-compose.yml"
if [[ "${1:-}" == "-f" ]]; then
    compose="$2"
    shift 2
fi
archivio="${1:?Indica il file di backup da ripristinare}"
[[ -f "$archivio" ]] || { echo "Archivio non trovato: $archivio" >&2; exit 2; }

# Su Windows (Git Bash) docker vuole il percorso nella forma C:/...
if command -v cygpath > /dev/null; then compose="$(cygpath -m "$compose")"; fi
dc() { docker compose -f "$compose" "$@"; }

lavoro="$(mktemp -d)"
trap 'rm -rf "$lavoro"' EXIT

if [[ "$archivio" == *.gpg ]]; then
    : "${GESTIONALE_BACKUP_PASSPHRASE:?Archivio cifrato: imposta GESTIONALE_BACKUP_PASSPHRASE}"
    dc exec -T -e GESTIONALE_BACKUP_PASSPHRASE db sh -c \
        'gpg --batch --quiet --homedir /tmp --pinentry-mode loopback --decrypt --passphrase-fd 3 3<<FINE
$GESTIONALE_BACKUP_PASSPHRASE
FINE' < "$archivio" | tar -C "$lavoro" -xf -
else
    tar -C "$lavoro" -xf "$archivio"
fi

echo "Controllo delle somme..."
(cd "$lavoro" && sha256sum -c --quiet SHA256SUMS) || { echo "Archivio danneggiato: somme di controllo diverse." >&2; exit 1; }
cat "$lavoro/info.txt"

# Mai sopra dati esistenti: il ripristino parte solo da un database appena creato.
vuoto="$(dc exec -T db psql -U postgres -d gestionale -At -c "SELECT to_regclass('sec.aziende') IS NULL")"
if [[ "$vuoto" != "t" ]]; then
    echo "Il database non è vuoto: ferma i servizi e ricrea i volumi (down -v), poi avvia solo il database." >&2
    exit 1
fi

echo "Ripristino del database..."
dc exec -T db pg_restore -U postgres -d gestionale --exit-on-error --single-transaction < "$lavoro/database.dump"

echo "Ripristino dei documenti..."
dc run --rm --no-deps -T --entrypoint tar api -C /dati/documenti -xzf - < "$lavoro/documenti.tar.gz"

echo "Ripristino completato. Avvia gli altri servizi con: docker compose -f $compose up -d"
