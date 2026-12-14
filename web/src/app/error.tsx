"use client";

import { Container, ErrorState } from "@/components/ui";
import { usePT } from "@/lib/i18n";

/** Last-resort boundary: an unexpected render error still shows a calm page, never a stack trace. */
export default function GlobalError({ reset }: { error: Error; reset: () => void }) {
  const t = usePT().errors;
  return <Container className="py-24"><ErrorState title={t.broken} message={t.reload} onRetry={reset} /></Container>;
}
