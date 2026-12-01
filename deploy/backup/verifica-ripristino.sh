#!/usr/bin/env bash
# Prova completa di backup e ripristino sulla demo locale, usata anche dalla CI:
# avvia la demo, conta le righe di ogni tabella, fa un backup cifrato, CANCELLA i volumi
# della demo, ripristina e controlla che righe, documenti e accesso siano come prima.
#
#   deploy/backup/verifica-ripristino.sh
#
# Tocca solo la demo (progetto gestionale-demo), mai l'ambiente di sviluppo.
set -euo pipefail
export MSYS_NO_PATHCONV=1

cartella="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
compose="$cartella/../docker-compose.demo.yml"
# Su Windows (Git Bash) docker vuole il percorso nella forma C:/...
if command -v cygpath > /dev/null; then compose="$(cygpath -m "$compose")"; fi
dc() { docker compose -f "$compose" "$@"; }

lavoro="$(mktemp -d)"
trap 'rm -rf "$lavoro"' EXIT
export GESTIONALE_BACKUP_PASSPHRASE="${GESTIONALE_BACKUP_PASSPHRASE:-passphrase-della-prova-di-ripristino}"

attendi_api() {
    for _ in $(seq 1 90); do
        if curl -fsS http://localhost:5225/api/installazione > /dev/null 2>&1; then
            return 0
        fi
        sleep 2
    done
    echo "L'API non risponde." >&2
    dc logs --tail 50 >&2
    return 1
}

conta_righe() {
    dc exec -T db psql -U postgres -d gestionale -At -v ON_ERROR_STOP=1 <<'SQL'
SELECT format('SELECT %L, count(*) FROM %I.%I', n.nspname || '.' || c.relname, n.nspname, c.relname)
FROM pg_class c
JOIN pg_namespace n ON n.oid = c.relnamespace
WHERE c.relkind IN ('r', 'p')
  AND n.nspname NOT IN ('pg_catalog', 'information_schema')
  AND n.nspname NOT LIKE 'pg_toast%'
ORDER BY 1
\gexec
SQL
}

echo "== Avvio della demo"
dc up -d --build
attendi_api

echo "== Documento di prova nel volume dei documenti"
dc run --rm --no-deps -T --entrypoint sh api -c 'echo "documento di prova" > /dati/documenti/prova-ripristino.txt'

conta_righe > "$lavoro/prima.txt"
echo "Tabelle contate: $(wc -l < "$lavoro/prima.txt"), righe: $(awk -F'|' '{s += $2} END {print s}' "$lavoro/prima.txt")"

echo "== Backup cifrato"
"$cartella/backup.sh" -f "$compose" "$lavoro"
archivio="$(ls "$lavoro"/gestionale-backup-*.tar.gpg)"

echo "== Cancellazione dei volumi e ripristino"
dc down -v
dc up -d --wait db
"$cartella/ripristina.sh" -f "$compose" "$archivio"
dc up -d
attendi_api

echo "== Controlli"
conta_righe > "$lavoro/dopo.txt"
if ! diff -u "$lavoro/prima.txt" "$lavoro/dopo.txt"; then
    echo "Righe diverse dopo il ripristino." >&2
    exit 1
fi

documento="$(dc run --rm --no-deps -T --entrypoint cat api /dati/documenti/prova-ripristino.txt)"
[[ "$documento" == "documento di prova" ]] || { echo "Documento di prova non ripristinato." >&2; exit 1; }

# I dati demo non si ricaricano e l'accesso funziona come prima.
dc logs dati-demo | grep -q "già un'azienda" || { echo "I dati demo sono stati ricaricati sopra il ripristino." >&2; exit 1; }
accesso="$(curl -fsS -H 'Content-Type: application/json' \
    -d '{"email":"tecnico@termo-demo.example","password":"prova-il-gestionale"}' http://localhost:5225/api/accesso)"
[[ "$accesso" == *'"esito":"completato"'* ]] || { echo "Accesso dopo il ripristino non riuscito: $accesso" >&2; exit 1; }

echo "Ripristino verificato: righe identiche, documenti presenti, accesso riuscito."
