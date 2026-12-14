import { Injectable, signal } from '@angular/core';

declare global {
  interface Window { TINO_API_BASE_URL?: string; }
}

export interface TinoUser { id: string; email: string; isAdministrator?: boolean; }
export interface ApiStory { id: string; title: string; slug: string; synopsis: string; isForSale: boolean; }
export interface ApiTextBook { id: string; title: string; source: string; chapters: Array<{number:number; title:string; start:number; end:number}>; pages: Array<{heading:string; paragraphs:string[]; quote:string|null}>; }
export interface ApiPlan {
  id: string; name: string; slug: string; description: string; amount: number;
  currency: string; interval: string; intervalCount: number; features: string[]; isActive: boolean;
}
export interface ApiEntitlement { storyId: string; slug: string; hasAccess: boolean; reason: string | null; }
export interface ApiSubscription {
  id: string; planName: string; planSlug: string; status: string;
  currentPeriodStart: string | null; currentPeriodEnd: string | null;
  cancelAtPeriodEnd: boolean; canceledAt: string | null; isActive: boolean;
}

@Injectable({ providedIn: 'root' })
export class TinoApi {
  readonly user = signal<TinoUser | null>(null);
  readonly sessionChecked = signal(false);
  readonly apiBase = (window.TINO_API_BASE_URL || '').replace(/\/$/, '') + '/api/v1';

  async request<T>(path: string, init: RequestInit = {}): Promise<T> {
    const headers = new Headers(init.headers);
    if (init.body && !headers.has('Content-Type')) headers.set('Content-Type', 'application/json');
    const response = await fetch(`${this.apiBase}${path}`, {
      ...init, headers, credentials: 'include',
    });
    if (!response.ok) {
      let message = `Request failed (${response.status}).`;
      try {
        const body = await response.json() as { title?: string; detail?: string; errors?: Record<string, string[]> };
        message = body.detail || body.title || Object.values(body.errors || {}).flat()[0] || message;
      } catch { /* Keep the status-based message. */ }
      throw new Error(message);
    }
    if (response.status === 204) return undefined as T;
    return await response.json() as T;
  }

  async checkSession(): Promise<TinoUser | null> {
    try {
      this.user.set(await this.request<TinoUser>('/auth/me'));
    } catch {
      this.user.set(null);
    } finally {
      this.sessionChecked.set(true);
    }
    return this.user();
  }

  async register(email: string, password: string): Promise<TinoUser> {
    const user = await this.request<TinoUser>('/auth/register', {
      method: 'POST', body: JSON.stringify({ email, password }),
    });
    this.user.set(user);
    return user;
  }

  async setInitialPassword(email: string, password: string, setupToken: string): Promise<TinoUser> {
    const user = await this.request<TinoUser>('/auth/set-initial-password', {
      method: 'POST', body: JSON.stringify({ email, password, setupToken }),
    });
    this.user.set(user);
    return user;
  }

  async login(email: string, password: string): Promise<TinoUser> {
    const user = await this.request<TinoUser>('/auth/login', {
      method: 'POST', body: JSON.stringify({ email, password }),
    });
    this.user.set(user);
    return user;
  }

  async logout(): Promise<void> {
    await this.request<void>('/auth/logout', { method: 'POST' });
    this.user.set(null);
  }

  plans(): Promise<ApiPlan[]> { return this.request<ApiPlan[]>('/plans'); }
  stories(): Promise<{ items: ApiStory[]; page: number; pageSize: number; totalCount: number }> {
    return this.request('/stories?page=1&pageSize=100');
  }
  entitlement(slug: string): Promise<ApiEntitlement> {
    return this.request<ApiEntitlement>(`/entitlements/${encodeURIComponent(slug)}`);
  }
  fullText(slug: string): Promise<ApiTextBook> {
    return this.request<ApiTextBook>(`/media/${encodeURIComponent(slug)}/text`);
  }
  currentSubscription(): Promise<ApiSubscription | null> {
    return this.request<ApiSubscription | null>('/subscriptions/current');
  }
  createStoryCheckout(slug: string, successUrl: string, cancelUrl: string): Promise<{ checkoutUrl: string; sessionId: string }> {
    return this.request(`/checkout/story/${encodeURIComponent(slug)}`, {
      method: 'POST', body: JSON.stringify({ successUrl, cancelUrl }),
    });
  }
  createSubscriptionCheckout(planSlug: string, successUrl: string, cancelUrl: string): Promise<{ checkoutUrl: string; sessionId: string }> {
    return this.request('/checkout', {
      method: 'POST', body: JSON.stringify({ planSlug, successUrl, cancelUrl }),
    });
  }
}
