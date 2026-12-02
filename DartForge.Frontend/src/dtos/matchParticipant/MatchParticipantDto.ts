import z from "zod";
import { tournamentPlayerDtoSchema } from "../tournamentPlayer/TournamentPlayerDto";

export const matchParticipantDtoSchema = z.object({
  id: z.number().int(),
  matchId: z.number().int(),
  tournamentPlayerId: z.number().int(),
  playerId: z.number().int(),
  playerName: z.string(),
  score: z.number().int(),
  isWinner: z.boolean(),
  tournamentPlayer: tournamentPlayerDtoSchema.nullable().optional(),
});

export type MatchParticipantDto = z.infer<typeof matchParticipantDtoSchema>;
