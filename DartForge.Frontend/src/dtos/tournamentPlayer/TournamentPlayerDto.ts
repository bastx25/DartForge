import z from "zod";
import { playerDtoSchema } from "../player/PlayerDto";
import { groupDtoSchema } from "../group/GroupDto";

export const tournamentPlayerDtoSchema = z.object({
  id: z.number().int(),
  tournamentId: z.number().int(),
  playerId: z.number().int(),
  groupId: z.number().int().nullable(),
  isQualifiedForKnockout: z.boolean(),
  player: playerDtoSchema.nullable(),
  group: groupDtoSchema.nullable().optional(),
});

export type TournamentPlayerDto = z.infer<typeof tournamentPlayerDtoSchema>;
