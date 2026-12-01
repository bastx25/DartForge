import z from "zod";

export const boardDtoSchema = z.object({
  id: z.number(),
  ownerId: z.string().optional(),
  locationId: z.number(),
  locationName: z.string().nullable().optional(),
  label: z.string().nullable().optional(),
  isActive: z.boolean(),
});

export type BoardDto = z.infer<typeof boardDtoSchema>;
