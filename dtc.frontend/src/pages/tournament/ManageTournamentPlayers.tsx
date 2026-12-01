import { Link, useParams } from "react-router";
import Header from "../../components/Header";
import { useEffect, useState } from "react";
import { getTournament, getTPlayers } from "../../services/tournamentService";
import type { TournamentPlayerDto } from "../../dtos/tournamentPlayer/TournamentPlayerDto";
import type { TournamentDetailDto } from "../../dtos/tournament/TournamentDto";
import { updateTPlayers } from "../../services/tournamentPlayerService";
import { formatPlayerDisplayName } from "../../utils/formatPlayerName";
import { getApiErrorMessage } from "../../utils/apiError";

export function ManageTournamentPlayers() {
  const { id } = useParams();
  const tournamentId = Number(id);
  const isValidTournamentId =
    Number.isInteger(tournamentId) && tournamentId > 0;

  const [tplayers, setTPlayers] = useState<TournamentPlayerDto[]>([]);
  const [selectedPlayerIds, setSelectedPlayerIds] = useState<number[]>([]);
  const [tournament, setTournament] = useState<TournamentDetailDto | null>(null);
  const [loading, setLoading] = useState(isValidTournamentId);
  const [saving, setSaving] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [success, setSuccess] = useState<string | null>(null);

  const selectedPlayers = selectedPlayerIds.length;

  const togglePlayer = (tPlayerId: number) => {
    setSelectedPlayerIds((current) =>
      current.includes(tPlayerId)
        ? current.filter((id) => id !== tPlayerId)
        : [...current, tPlayerId],
    );
    setSuccess(null);
  };

  useEffect(() => {
    if (!isValidTournamentId) {
      return;
    }

    async function load() {
      try {
        setLoading(true);
        setError(null);
        const [tournamentData, tPlayerData] = await Promise.all([
          getTournament(tournamentId),
          getTPlayers(tournamentId),
        ]);

        setTournament(tournamentData);
        setTPlayers(tPlayerData);

        setSelectedPlayerIds(
          tPlayerData
            .filter((p) => p.isQualifiedForKnockout)
            .map((p) => p.id),
        );
      } catch (err) {
        console.error(err);
        setError(
          getApiErrorMessage(
            err,
            "Die Turnierteilnehmer konnten nicht geladen werden.",
          ),
        );
      } finally {
        setLoading(false);
      }
    }

    void load();
  }, [tournamentId, isValidTournamentId]);

  const handleSaveQualified = async () => {
    try {
      setSaving(true);
      setError(null);
      setSuccess(null);

      const updatedTPlayers = tplayers.map((p) => ({
        ...p,
        isQualifiedForKnockout: selectedPlayerIds.includes(p.id),
      }));

      const saved = await updateTPlayers(updatedTPlayers);
      setTPlayers(saved);
      setSelectedPlayerIds(
        saved.filter((p) => p.isQualifiedForKnockout).map((p) => p.id),
      );
      setSuccess("K.-o.-Qualifikation wurde erfolgreich gespeichert.");
    } catch (err) {
      console.error(err);
      setError(
        getApiErrorMessage(
          err,
          "Die Qualifikationsdaten konnten nicht gespeichert werden.",
        ),
      );
    } finally {
      setSaving(false);
    }
  };

  if (!isValidTournamentId) {
    return (
      <>
        <Header />
        <main className="mx-auto max-w-4xl px-4 py-10 text-sm text-red-600">
          Ungültige Turnier-ID.
        </main>
      </>
    );
  }

  return (
    <div className="min-h-screen bg-gray-50">
      <Header />

      <main className="mx-auto w-full max-w-4xl px-4 py-10 sm:px-6 lg:px-8">
        <div className="mb-6">
          <Link
            to={`/tournaments/${tournamentId}/manage`}
            className="text-sm font-medium text-blue-600 hover:text-blue-700"
          >
            ← Zurück zur Turnierverwaltung
          </Link>
        </div>

        {(error || success) && (
          <div
            className={`mb-6 rounded-lg border p-4 text-sm ${
              error
                ? "border-red-500/20 bg-red-500/10 text-red-600"
                : "border-green-500/20 bg-green-500/10 text-green-700"
            }`}
          >
            {error ?? success}
          </div>
        )}

        {loading ? (
          <div className="rounded-xl border border-gray-200 bg-white p-10 text-center text-sm text-gray-400 shadow-sm">
            Teilnehmer werden geladen...
          </div>
        ) : (
          <section className="overflow-hidden rounded-xl border border-gray-200 bg-white shadow-sm">
            <div className="flex flex-col gap-3 border-b border-gray-200 px-6 py-5 sm:flex-row sm:items-center sm:justify-between sm:px-8">
              <div>
                <h2 className="text-lg font-semibold text-gray-900">
                  {tournament ? `${tournament.name} · Teilnehmer` : "Teilnehmer"}
                </h2>
                <p className="mt-1 text-sm text-gray-500">
                  Lege fest, welche Teilnehmer für die K.-o.-Phase qualifiziert
                  sind.
                </p>
              </div>

              <button
                type="button"
                disabled={saving || tplayers.length === 0}
                onClick={() => void handleSaveQualified()}
                className="rounded-lg bg-blue-600 px-4 py-2 text-sm font-medium text-white transition hover:bg-blue-700 focus:outline-none focus:ring-2 focus:ring-blue-500 focus:ring-offset-2 disabled:cursor-not-allowed disabled:opacity-60"
              >
                {saving ? "Speichert..." : "Speichern"}
              </button>
            </div>

            <div className="flex items-center justify-between border-b border-gray-100 bg-gray-50 px-6 py-3 sm:px-8">
              <span className="text-sm font-medium text-gray-700">
                {selectedPlayers} von {tplayers.length} qualifiziert
              </span>
              <div className="flex gap-3">
                <button
                  type="button"
                  onClick={() =>
                    setSelectedPlayerIds(tplayers.map((p) => p.id))
                  }
                  className="text-xs font-medium text-blue-600 hover:text-blue-700"
                >
                  Alle auswählen
                </button>
                <button
                  type="button"
                  onClick={() => setSelectedPlayerIds([])}
                  className="text-xs font-medium text-gray-500 hover:text-gray-700"
                >
                  Keine
                </button>
              </div>
            </div>

            <div className="divide-y divide-gray-100">
              {tplayers.map((tPlayer) => {
                const selected = selectedPlayerIds.includes(tPlayer.id);

                return (
                  <label
                    key={tPlayer.id}
                    className="flex cursor-pointer items-center justify-between gap-3 px-6 py-3 transition hover:bg-gray-50 sm:px-8"
                  >
                    <div className="flex items-center gap-3 min-w-0">
                      <input
                        type="checkbox"
                        checked={selected}
                        onChange={() => togglePlayer(tPlayer.id)}
                        className="h-4 w-4 rounded border-gray-300 text-blue-600 focus:ring-blue-500"
                      />

                      <span className="min-w-0">
                        <span className="block truncate text-sm font-medium text-gray-900">
                          {formatPlayerDisplayName(
                            tPlayer.player,
                            `Spieler #${tPlayer.playerId}`,
                          )}
                        </span>

                        {tPlayer.player?.nickname && (
                          <span className="block text-xs text-gray-500">
                            @{tPlayer.player.nickname}
                          </span>
                        )}
                      </span>
                    </div>

                    {tPlayer.group && (
                      <span className="shrink-0 rounded-full bg-gray-100 px-2.5 py-0.5 text-xs font-medium text-gray-600">
                        {tPlayer.group.name}
                      </span>
                    )}
                  </label>
                );
              })}

              {tplayers.length === 0 && (
                <div className="px-8 py-10 text-center text-sm text-gray-500">
                  Es sind noch keine Teilnehmer für dieses Turnier registriert.
                  Erstelle zuerst Gruppen auf der Verwaltungsseite.
                </div>
              )}
            </div>
          </section>
        )}
      </main>
    </div>
  );
}
