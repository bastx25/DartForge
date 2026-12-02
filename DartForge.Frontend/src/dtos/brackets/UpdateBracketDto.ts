import z from "zod";
import { BracketStatus } from "../../enums/BracketStatus";

export const updateBracketDtoSchema = z.object({
  sequence: z.number().int().min(1),
  name: z.string().max(100).nullable(),
  plannedStart: z.iso.datetime({ offset: true }),
  plannedEnd: z.iso.datetime({ offset: true }).nullable(),
  status: z.enum(BracketStatus),
});

export type UpdateBracketDto = z.infer<typeof updateBracketDtoSchema>;
