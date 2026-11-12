import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { vi } from 'vitest';
import { TestBed } from '@angular/core/testing';
import { DemoService } from './demo.service';

describe('Demo configuration', () => {
  let http: HttpTestingController;
  let demo: DemoService;
  beforeEach(() => {
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting()] });
    http = TestBed.inject(HttpTestingController);
    demo = TestBed.inject(DemoService);
  });
  afterEach(() => { http.verify(); vi.useRealTimers(); });
  it('keeps the normal application unchanged when disabled', async () => {
    const loading = demo.load();
    http.expectOne('/api/demo').flush({ enabled: false });
    await loading;
    expect(demo.enabled()).toBe(false);
    expect(demo.accounts()).toEqual([]);
    expect(demo.unavailable()).toBe(false);
  });
  it('loads only the two public accounts without storing unknown fields', async () => {
    const loading = demo.load();
    const accounts = (['User', 'Technician'] as const).map(role => ({ role, email: `${role}@demo.helpdesk.test`, password: crypto.randomUUID() }));
    http.expectOne('/api/demo').flush({ enabled: true, accounts });
    await loading;
    expect(demo.enabled()).toBe(true);
    expect(demo.accounts().map(a => a.role)).toEqual(['User', 'Technician']);
  });
  it.each([
    { enabled: true, accounts: [{ role: 'Admin' }] },
    { enabled: true, accounts: [] },
    { enabled: 'true' },
    null,
  ])('rejects malformed or administrative credentials', async value => {
    const loading = demo.load();
    http.expectOne('/api/demo').flush(value);
    await loading;
    expect(demo.enabled()).toBe(false);
    expect(demo.accounts()).toEqual([]);
    expect(demo.unavailable()).toBe(true);
  });
  it('retries temporary GET failures and recovers', async () => {
    vi.useFakeTimers();
    const loading = demo.load();
    http.expectOne('/api/demo').flush({}, { status: 503, statusText: 'Unavailable' });
    await vi.advanceTimersByTimeAsync(500);
    const request = http.expectOne('/api/demo');
    expect(request.request.method).toBe('GET');
    request.flush({ enabled: false });
    await loading;
    expect(demo.unavailable()).toBe(false);
  });
  it('stops after three attempts on network failures', async () => {
    vi.useFakeTimers();
    const loading = demo.load();
    http.expectOne('/api/demo').error(new ProgressEvent('error'));
    await vi.advanceTimersByTimeAsync(500);
    http.expectOne('/api/demo').error(new ProgressEvent('error'));
    await vi.advanceTimersByTimeAsync(1000);
    http.expectOne('/api/demo').error(new ProgressEvent('error'));
    await loading;
    expect(demo.unavailable()).toBe(true);
    expect(demo.accounts()).toEqual([]);
  });
  it('retries GET timeouts but stops after the final timeout', async () => {
    vi.useFakeTimers();
    const loading = demo.load();
    http.expectOne('/api/demo');
    await vi.advanceTimersByTimeAsync(5500);
    http.expectOne('/api/demo');
    await vi.advanceTimersByTimeAsync(6000);
    http.expectOne('/api/demo');
    await vi.advanceTimersByTimeAsync(5000);
    await loading;
    expect(demo.unavailable()).toBe(true);
  });
  it('does not retain public credentials after a failed refresh', async () => {
    const loading = demo.load();
    http.expectOne('/api/demo').flush({}, { status: 400, statusText: 'Bad Request' });
    await loading;
    expect(demo.accounts()).toEqual([]);
    expect(demo.unavailable()).toBe(true);
  });
});
