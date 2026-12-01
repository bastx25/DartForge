import axios from "axios";

export function getApiErrorMessage(error: unknown, fallback: string): string {
  if (axios.isAxiosError(error)) {
    const status = error.response?.status;
    const data = error.response?.data as
      | string
      | { message?: string; title?: string; errors?: Record<string, string[]> }
      | undefined;

    if (typeof data === "string" && data.trim().length > 0) {
      return data.trim();
    }

    if (data && typeof data === "object") {
      if (typeof data.message === "string" && data.message.trim().length > 0) {
        return data.message.trim();
      }

      if (data.errors && typeof data.errors === "object") {
        const firstKey = Object.keys(data.errors)[0];
        const firstErr = firstKey ? data.errors[firstKey]?.[0] : undefined;
        if (firstErr) {
          return firstErr;
        }
      }

      if (typeof data.title === "string" && data.title.trim().length > 0) {
        return data.title.trim();
      }
    }

    if (status === 401) {
      return "Deine Sitzung ist abgelaufen. Bitte melde dich erneut an.";
    }

    if (status === 403) {
      return "Zugriff verweigert. Du hast keine Berechtigung für diese Aktion.";
    }

    if (!error.response) {
      return "Verbindung zur API fehlgeschlagen. Bitte prüfe, ob der Server erreichbar ist.";
    }
  }

  if (error instanceof Error && error.message.trim().length > 0) {
    return error.message;
  }

  return fallback;
}
