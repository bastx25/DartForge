import z from "zod";
import { TournamentMode } from "../../enums/TournamentMode";
import { KnockoutDrawMode } from "../../enums/KnockoutDrawMode";

export const updateTournamentConfigDtoSchema = z.object({
  mode: z.enum(TournamentMode),
  matchDurationMinutes: z.number().int().min(1).max(240),
  breakBetweenMatchesMinutes: z.number().int().min(0).max(120),
  groupCount: z.number().int().min(1).max(64),
  playersPerGroup: z.number().int().min(1).max(64).nullable(),
  qualifiersPerGroup: z.number().int().min(1).max(64),
  knockoutDrawMode: z.enum(KnockoutDrawMode),
});

export type UpdateTournamentConfigDto = z.infer<
  typeof updateTournamentConfigDtoSchema
>;
