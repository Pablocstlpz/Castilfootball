import { Injectable } from '@angular/core';
import { CanActivate, Router, UrlTree } from '@angular/router';
import { Authentication } from '../services/authentication';

@Injectable({ providedIn: 'root' })
export class NoAuthGuard implements CanActivate {
  constructor(
    private authService: Authentication,
    private router: Router,
  ) {}

  canActivate(): boolean | UrlTree {
    if (this.authService.haySesionActiva()) {
      return this.router.createUrlTree(['/']);
    }
    return true;
  }
}
