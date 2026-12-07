import { Component } from '@angular/core';
import { RouterOutlet } from '@angular/router';

/** Root: only hosts the router. Each area has its own layout as a route. */
@Component({
  selector: 'app-root',
  imports: [RouterOutlet],
  template: '<router-outlet />',
})
export class App {}
