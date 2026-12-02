import { TestBed } from '@angular/core/testing';
import { AuthService } from './auth.service';

/** Unsigned JWT with the given payload; the client only decodes it, the API verifies it. */
function jwt(payload: object): string {
  const encode = (part: object) => btoa(JSON.stringify(part)).replace(/=+$/, '');
  return `${encode({ alg: 'HS256' })}.${encode(payload)}.signature`;
}

describe('AuthService', () => {
  afterEach(() => localStorage.clear());

  it('reads the user id from the nameid claim the API issues', () => {
    const auth = TestBed.inject(AuthService);
    auth.setToken(jwt({ nameid: 'user-1', exp: Date.now() / 1000 + 3600 }));

    expect(auth.isLoggedIn()).toBe(true);
    expect(auth.userId()).toBe('user-1');
  });

  it('drops an expired token on startup', () => {
    localStorage.setItem('sizzle.token', jwt({ nameid: 'user-1', exp: Date.now() / 1000 - 60 }));
    const auth = TestBed.inject(AuthService);

    expect(auth.isLoggedIn()).toBe(false);
    expect(localStorage.getItem('sizzle.token')).toBeNull();
  });

  it('reads roles from the token, as one value or a list', () => {
    const auth = TestBed.inject(AuthService);
    auth.setToken(jwt({ nameid: 'user-1', role: 'Admin' }));
    expect(auth.roles()).toEqual(['Admin']);
    expect(auth.isAdmin()).toBe(true);

    auth.setToken(jwt({ nameid: 'user-1', role: ['Editor', 'admin'] }));
    expect(auth.isAdmin()).toBe(true);

    auth.setToken(jwt({ nameid: 'user-2' }));
    expect(auth.roles()).toEqual([]);
    expect(auth.isAdmin()).toBe(false);
  });

  it('forgets the banned state when the token changes', () => {
    const auth = TestBed.inject(AuthService);
    auth.setToken(jwt({ nameid: 'user-1' }));
    auth.banned.set(true);
    auth.logout();

    expect(auth.banned()).toBe(false);
  });

  it('logs out', () => {
    const auth = TestBed.inject(AuthService);
    auth.setToken(jwt({ nameid: 'user-1' }));
    auth.logout();

    expect(auth.userId()).toBeNull();
    expect(localStorage.getItem('sizzle.token')).toBeNull();
  });
});
