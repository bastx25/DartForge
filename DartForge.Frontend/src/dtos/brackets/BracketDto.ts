import z from "zod";
import { BracketStatus } from "../../enums/BracketStatus";

export const bracketDtoSchema = z.object({
  id: z.number().int(),
  tournamentId: z.number().int(),
  sequence: z.number().int(),
  name: z.string().max(100).nullable(),
  plannedStart: z.iso.datetime({ offset: true }),
  plannedEnd: z.iso.datetime({ offset: true }).nullable(),
  status: z.enum(BracketStatus),
});

export type BracketDto = z.infer<typeof bracketDtoSchema>;
