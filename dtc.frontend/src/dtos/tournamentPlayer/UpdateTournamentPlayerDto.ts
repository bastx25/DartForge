import z from "zod";

export const updateTournamentPlayerDtoSchema = z.object({
  groupId: z.number().int().nullable(),
  isQualifiedForKnockout: z.boolean(),
});

export type UpdateTournamentPlayerDto = z.infer<
  typeof updateTournamentPlayerDtoSchema
>;
