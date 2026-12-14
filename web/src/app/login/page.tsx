"use client";

import { Suspense, useState } from "react";
import { useRouter, useSearchParams } from "next/navigation";
import { api, errorMessage } from "@/lib/api";
import { setSession } from "@/lib/session";
import type { AuthResponse, Role } from "@/lib/types";
import { Button, Eyebrow, Notice } from "@/components/ui";
import { ArrowRight, Briefcase, Gavel, KeyRound, LogIn, Palette } from "lucide-react";
import { useT } from "@/lib/i18n";

const DEV_CODE = "12345";
const DEMO = {
  client: { phone: "+998900000004", role: "Client" as Role, who: "" },
  designer: { phone: "+998900000011", role: "Designer" as Role, who: "Nodira Yusupova" },
  admin: { phone: "+998900000001", role: "Admin" as Role, who: "" },
};

function LoginForm() {
  const t = useT();
  const router = useRouter();
  const next = useSearchParams().get("next");
  const [phone, setPhone] = useState("+998");
  const [code, setCode] = useState("");
  const [role, setRole] = useState<Role>("Client");
  const [step, setStep] = useState<"phone" | "code">("phone");
  const [busy, setBusy] = useState<string | null>(null);
  const [error, setError] = useState<string | null>(null);

  const finish = (auth: AuthResponse) => {
    setSession(auth);
    router.push(next ?? (auth.user.role === "Client" ? "/client/new" : auth.user.role === "Admin" ? "/admin" : "/client"));
  };

  const verify = async (p: string, c: string, r: Role, key: string) => {
    setBusy(key); setError(null);
    try { finish(await api<AuthResponse>("/api/auth/verify-otp", { body: { phone: p, code: c, role: r }, token: null })); }
    catch (e) { setError(errorMessage(e)); setBusy(null); }
  };

  const sendCode = async () => {
    setBusy("send"); setError(null);
    try { await api("/api/auth/send-otp", { body: { phone }, token: null }); setStep("code"); }
    catch (e) { setError(errorMessage(e)); }
    finally { setBusy(null); }
  };

  return (
    <div className="grid min-h-[calc(100vh-80px)] grid-cols-[1.1fr_1fr]">
      <section className="relative flex flex-col justify-between overflow-hidden border-r rule bg-paper-deep px-16 py-20">
        <div aria-hidden className="satin absolute inset-x-[-20%] top-[-6%] h-[46%] opacity-80" />
        <span />
        <div className="stagger">
          <h1 className="display relative text-[88px] leading-[0.95]">{t.login.h1a}<br /><em>{t.login.h1em}</em></h1>
          <p className="mt-10 max-w-md text-[17px] leading-relaxed text-ink-soft">
            {t.login.lead}
          </p>
        </div>
        <div className="flex gap-16 border-t rule pt-8">
          {t.login.pillars.map(([a, b]) => (
            <div key={a}><div className="display text-2xl">{a}</div><div className="eyebrow mt-1">{b}</div></div>
          ))}
        </div>
      </section>

      <section className="flex items-center justify-center px-16 py-20">
        <div className="w-full max-w-[440px] animate-rise">
          <Eyebrow>{t.login.demo}</Eyebrow>
          <div className="mt-5 space-y-3">
            {Object.entries(DEMO).map(([key, d]) => (
              <button key={key} onClick={() => verify(d.phone, DEV_CODE, d.role, key)} disabled={!!busy}
                className="group flex w-full items-center justify-between rounded-[20px] border rule bg-white/60 px-6 py-5 text-left transition-[background-color,color,transform] duration-200 active:scale-[0.98] hover:bg-ink hover:text-paper disabled:opacity-50">
                <span>
                  <span className="flex items-center gap-2 text-[14px] font-medium">{key === "client" ? <Briefcase size={16} strokeWidth={1.75} aria-hidden /> : key === "admin" ? <Gavel size={16} strokeWidth={1.75} aria-hidden /> : <Palette size={16} strokeWidth={1.75} aria-hidden />}{key === "client" ? t.login.asClient : key === "admin" ? t.admin.asAdmin : t.login.asDesigner}</span>
                  <span className="mt-1.5 block text-[13px] text-muted group-hover:text-paper/70">{key === "client" ? t.login.clientWho : key === "admin" ? t.admin.adminWho : d.who} · {d.phone}</span>
                </span>
                <span className="transition-transform duration-300 group-hover:translate-x-1">
                  {busy === key ? <span className="block h-4 w-4 animate-spin rounded-full border border-current border-t-transparent" /> : <ArrowRight size={20} strokeWidth={1.75} aria-hidden />}
                </span>
              </button>
            ))}
          </div>

          <div className="my-12 flex items-center gap-5"><span className="h-px flex-1 bg-line" /><Eyebrow>{t.login.or}</Eyebrow><span className="h-px flex-1 bg-line" /></div>

          <form onSubmit={e => { e.preventDefault(); if (step === "phone") void sendCode(); else void verify(phone, code, role, "form"); }} className="space-y-6">
            <label className="block">
              <Eyebrow>{t.login.phone}</Eyebrow>
              <input value={phone} onChange={e => setPhone(e.target.value)} disabled={step === "code"}
                className="mt-2 w-full rounded-2xl border border-line bg-white/70 px-4 py-3 text-xl outline-none transition-colors focus:border-ink disabled:text-muted" />
            </label>
            {step === "code" && (
              <div className="animate-rise space-y-6">
                <label className="block">
                  <Eyebrow>{t.login.code(DEV_CODE)}</Eyebrow>
                  <input value={code} onChange={e => setCode(e.target.value)} autoFocus inputMode="numeric" maxLength={6}
                    className="mt-2 w-full rounded-2xl border border-line bg-white/70 px-4 py-3 text-xl tracking-[0.5em] outline-none focus:border-ink" />
                </label>
                <div>
                  <Eyebrow>{t.login.role}</Eyebrow>
                  <div className="mt-3 grid grid-cols-2 gap-3">
                    {(["Client", "Designer"] as Role[]).map(r => (
                      <button type="button" key={r} onClick={() => setRole(r)}
                        className={`rounded-full border py-3 text-[14px] font-medium transition-colors ${role === r ? "border-ink bg-ink text-paper" : "rule text-muted hover:border-ink"}`}>
                        {t.nav.roles[r]}
                      </button>
                    ))}
                  </div>
                </div>
              </div>
            )}
            {error && <Notice>{error}</Notice>}
            <Button type="submit" className="w-full" busy={busy === "send" || busy === "form"}>
              {step === "phone" ? <><KeyRound size={18} strokeWidth={1.75} aria-hidden />{t.login.getCode}</> : <><LogIn size={18} strokeWidth={1.75} aria-hidden />{t.login.enter}</>}
            </Button>
          </form>
        </div>
      </section>
    </div>
  );
}

export default function LoginPage() {
  return <Suspense><LoginForm /></Suspense>;
}
