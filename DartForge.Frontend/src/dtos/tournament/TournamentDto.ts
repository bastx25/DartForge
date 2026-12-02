import z from "zod";
import { TournamentStatus } from "../../enums/TournamentStatus";
import { tournamentConfigDtoSchema } from "../tournamentConfig/TournamentConfigDto";
import { groupDtoSchema } from "../group/GroupDto";
import { bracketDtoSchema } from "../brackets/BracketDto";

export const tournamentDtoSchema = z.object({
  id: z.number().int(),
  ownerId: z.string().optional(),
  locationId: z.number().int(),
  name: z.string(),
  code: z.string(),
  description: z.string().nullable(),
  status: z.enum(TournamentStatus),
  startDate: z.string(),
  config: tournamentConfigDtoSchema.nullable().optional(),
});

export type TournamentDto = z.infer<typeof tournamentDtoSchema>;

export const tournamentDetailDtoSchema = tournamentDtoSchema.extend({
  locationName: z.string().nullable().optional(),
  playerCount: z.number().int(),
  configurations: z.array(tournamentConfigDtoSchema),
  groups: z.array(groupDtoSchema),
  brackets: z.array(bracketDtoSchema),
});

export type TournamentDetailDto = z.infer<typeof tournamentDetailDtoSchema>;
