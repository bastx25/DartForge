import z from "zod";

export const groupDtoSchema = z.object({
  id: z.number(),
  tournamentId: z.number(),
  sequence: z.number(),
  name: z.string(),
  qualifiersPerGroup: z.number(),
  isTiebreaker: z.boolean().optional(),
  sourceGroupId: z.number().nullable().optional(),
  sourceGroupName: z.string().nullable().optional(),
});

export type GroupDto = z.infer<typeof groupDtoSchema>;
