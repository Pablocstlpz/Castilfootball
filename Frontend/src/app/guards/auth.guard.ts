import { Injectable } from '@angular/core';
import { CanActivate, Router, UrlTree } from '@angular/router';
import { Authentication } from '../services/authentication';

@Injectable({ providedIn: 'root' })
export class AuthGuard implements CanActivate {
  constructor(
    private authService: Authentication,
    private router: Router,
  ) {}

  canActivate(): boolean | UrlTree {
    if (this.authService.haySesionActiva()) {
      return true;
    }

    return this.router.createUrlTree(['/login']);
  }
}
