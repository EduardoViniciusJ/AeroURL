import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';

import { routes } from './app.routes';

describe('routes', () => {
  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideRouter(routes), provideHttpClient(), provideHttpClientTesting()],
    });
  });

  it('shows the home page with the headline at /', async () => {
    const harness = await RouterTestingHarness.create('/');

    expect(harness.routeNativeElement?.textContent).toContain('Links curtos');
    expect(harness.routeNativeElement?.querySelector('h1')).not.toBeNull();
    expect(harness.routeNativeElement?.querySelector('app-shorten-form')).not.toBeNull();
  });

  it('sends an unknown screen back to /', async () => {
    const harness = await RouterTestingHarness.create();

    await harness.navigateByUrl('/app/does-not-exist');

    expect(TestBed.inject(Router).url).toBe('/');
  });
});
