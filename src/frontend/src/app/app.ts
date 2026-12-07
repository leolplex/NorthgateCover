import { Component } from '@angular/core';
import { RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { AgentNameField } from './core/agent-name-field';

@Component({
  imports: [RouterOutlet, RouterLink, RouterLinkActive, AgentNameField],
  selector: 'app-root',
  styleUrl: './app.scss',
  templateUrl: './app.html',
})
export class App {}
