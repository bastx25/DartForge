import { useState } from "react";

import { createTournament } from "../services/tournamentService";
import type { CreateTournamentDto } from "../dtos/tournament/CreateTournamentDto";
import { getApiErrorMessage } from "../utils/apiError";

export function useCreateTournament() {
  const [adding, setAdding] = useState(false);
  const [error, setError] = useState<string | null>(null);

  const handleAdd = async (tournament: CreateTournamentDto) => {
    try {
      setAdding(true);
      setError(null);

      return await createTournament(tournament);
    } catch (error) {
      console.error("Fehler beim Erstellen des Turniers:", error);
      setError(
        getApiErrorMessage(error, "Das Turnier konnte nicht erstellt werden."),
      );
      return null;
    } finally {
      setAdding(false);
    }
  };

  return {
    adding,
    error,
    handleAdd,
  };
}
