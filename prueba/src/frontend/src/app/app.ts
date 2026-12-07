import { Component, inject } from '@angular/core';
import { RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { AgentNameField } from './core/agent-name-field';
import { AppHeader } from './core/app-header';
import { APP_FEATURES } from './core/features';

@Component({
  imports: [RouterOutlet, RouterLink, RouterLinkActive, AgentNameField, AppHeader],
  selector: 'app-root',
  styleUrl: './app.scss',
  templateUrl: './app.html',
})
export class App {
  /** The case view's header replaces the page links while its flag is on (011 research R-9). */
  protected readonly caseView = inject(APP_FEATURES).caseView;
}
