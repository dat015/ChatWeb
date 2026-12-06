import type { ReactNode } from 'react';

interface AuthLayoutProps {
  title: string;
  footer: ReactNode;
  children: ReactNode;
}

export function AuthLayout({ title, footer, children }: AuthLayoutProps) {
  return (
    <main className="auth-page">
      <section className="auth-card">
        <div className="auth-card__brand">
          <span className="brand-mark" aria-hidden="true">
            💬
          </span>
          ChatWeb
        </div>
        <h1 className="auth-card__title">{title}</h1>
        {children}
        <p className="auth-card__footer">{footer}</p>
      </section>
    </main>
  );
}
