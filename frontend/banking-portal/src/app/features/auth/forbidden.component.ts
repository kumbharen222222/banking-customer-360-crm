import { Component } from '@angular/core';
import { RouterLink } from '@angular/router';
@Component({ standalone:true, imports:[RouterLink], template:`<section class="state-page"><h1>403 — Forbidden</h1><p>You do not have permission to access this resource.</p><a routerLink="/dashboard">Return to dashboard</a></section>` })
export class ForbiddenComponent {}
