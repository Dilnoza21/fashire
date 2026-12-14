"use client";

import { Container, ErrorState } from "@/components/ui";

/** Last-resort boundary: an unexpected render error still shows a calm page, never a stack trace. */
export default function GlobalError({ reset }: { error: Error; reset: () => void }) {
  return <Container className="py-24"><ErrorState title="Nimadir noto'g'ri ketdi" message="Sahifani qayta yuklab ko'ring." onRetry={reset} /></Container>;
}
