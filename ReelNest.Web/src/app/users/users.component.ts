import { Component, ElementRef, OnDestroy, OnInit, ViewChild, computed, inject, signal } from '@angular/core';
import { CdkPortal } from '@angular/cdk/portal';
import { MatDialog } from '@angular/material/dialog';
import { Observable, Subscription, finalize } from 'rxjs';
import { BottomBar } from '../bottom-bar';
import { AppUser, ReelNestApiService } from '../service/reelnest-api.service';
import { ConfirmUserChangeDialogComponent, UserChangeQuestion } from './confirm-user-change-dialog.component';
import { refusal } from '../refusal';

/** `/users`: the family's users, for an admin in `local` mode (USER-8); the list is the API's. */
@Component({
  selector: 'app-users',
  standalone: false,
  templateUrl: './users.component.html',
  styleUrl: './users.component.css'
})
export class UsersComponent implements OnInit, OnDestroy {
  /** The user count, shown in the bottom bar. */
  @ViewChild(CdkPortal, { static: true }) private bottomBarContent!: CdkPortal;

  private readonly bottomBar = inject(BottomBar);
  private readonly api = inject(ReelNestApiService);
  private readonly dialog = inject(MatDialog);
  private reading?: Subscription;

  /** Null until the first answer. */
  readonly users = signal<AppUser[] | null>(null);
  /** The signed-in admin's id, for the own-row rule (R65); null until known. */
  readonly myId = signal<string | null>(null);
  /** True when `Account/me` failed: no row offers a change until it answers (R65). */
  readonly meFailed = signal(false);
  /** Why the last read failed; Retry only where trying again can help. Null after a successful read. */
  readonly loadError = signal<{ message: string, retry: boolean } | null>(null);
  readonly loading = signal(false);

  readonly statusMessage = computed(() => {
    const users = this.users();
    const loadError = this.loadError();
    if (loadError) {
      return loadError.message;
    }
    if (this.meFailed()) {
      return 'Could not tell who is signed in.';
    }
    if (!users) {
      return 'Loading users...';
    }
    return users.length === 1 ? '1 user' : `${users.length} users`;
  });

  /** The new user as typed; the role is `user` unless Admin is ticked. Kept when the API refuses it. */
  newUser = emptyNewUser();

  creating = false;
  /** Why the API refused the last new user (R57). */
  addError: string | null = null;

  /** The user whose row shows the password field; one at a time. */
  resettingId: string | null = null;
  newPassword = '';
  savingPassword = false;
  /** Why the API refused the last password (R59); shown in that row. */
  resetError: string | null = null;
  /** Why the last change failed outside a field. */
  actionError: string | null = null;
  /** What the last change did, when the list alone does not show it. */
  notice: string | null = null;

  /** The password field takes the focus when it appears, after this render. */
  @ViewChild('passwordField') private set passwordField(field: ElementRef<HTMLInputElement> | undefined) {
    if (field) {
      setTimeout(() => field.nativeElement.focus());
    }
  }

  canCreate(): boolean {
    const { name, email, password } = this.newUser;
    return !!name.trim() && !!email.trim() && !!password && !this.creating;
  }

  /** Sends the new user, the name trimmed; the API checks it (R57), the list is read again either way. */
  create(): void {
    if (!this.canCreate()) {
      return;
    }

    const typed = { ...this.newUser };
    const name = typed.name.trim();
    this.creating = true;
    this.addError = null;
    this.api.createUser({ name, email: typed.email.trim(), password: typed.password, role: typed.admin ? 'admin' : 'user' }).pipe(
      finalize(() => {
        this.creating = false;
        this.reload();
      })
    ).subscribe({
      next: () => {
        // A form changed while the request was in flight is the next user, not this one.
        if (sameNewUser(this.newUser, typed)) {
          this.newUser = emptyNewUser();
        }
      },
      error: error => this.addError = refusal(error, `Could not create ${name}.`),
    });
  }

  /** Asks first (R66), then disables. */
  disable(user: AppUser): void {
    this.confirmThen({
      title: 'Disable user?',
      name: user.name,
      hint: 'They are signed out at their next click and cannot sign in until enabled again.',
      action: 'Disable',
    }, () => this.change(user, this.api.setUserEnabled(user.id, false)));
  }

  /** Enables without asking (R66); for a waiting sign-up this is Approve, which ends waiting (R69). */
  enable(user: AppUser): void {
    this.change(user, this.api.setUserEnabled(user.id, true));
  }

  makeAdmin(user: AppUser): void {
    this.change(user, this.api.setUserRole(user.id, 'admin'));
  }

  /** Asks first (R66), then makes them a member from their next request (R60). */
  removeAdmin(user: AppUser): void {
    this.confirmThen({
      title: 'Remove admin?',
      name: user.name,
      hint: 'From their next click they are a member and can no longer manage users.',
      action: 'Remove admin',
    }, () => this.change(user, this.api.setUserRole(user.id, 'user')));
  }

  private confirmThen(question: UserChangeQuestion, then: () => void): void {
    this.dialog.open(ConfirmUserChangeDialogComponent, { data: question, width: '420px' })
      .afterClosed()
      .subscribe(confirmed => {
        if (confirmed) {
          then();
        }
      });
  }

  startReset(user: AppUser): void {
    this.resettingId = user.id;
    this.newPassword = '';
    this.resetError = null;
  }

  cancelReset(): void {
    this.resettingId = null;
    this.resetError = null;
  }

  /** Closes this user's field; another row's field, opened while this one saved, stays. */
  private closeReset(user: AppUser): void {
    if (this.resettingId === user.id) {
      this.resettingId = null;
    }
  }

  /** Sends the new password; a refused one keeps the field open with the reason (R59). */
  resetPassword(user: AppUser): void {
    if (!this.newPassword || this.savingPassword) {
      return;
    }

    this.savingPassword = true;
    this.resetError = null;
    this.change(user, this.api.resetUserPassword(user.id, this.newPassword).pipe(finalize(() => this.savingPassword = false)), {
      done: () => {
        this.closeReset(user);
        this.notice = `${user.name}'s password was reset; they are signed out.`;
      },
      invalid: error => this.resetError = refusal(error, `Could not reset ${user.name}'s password.`),
    });
  }

  /**
   * Sends one change to this user; the list is read again either way. A user gone elsewhere (404) or a refusal
   * the page has no field for (409, 500) shows above the list; `invalid` takes a 400 the page shows in a field.
   */
  private change(user: AppUser, call: Observable<void>, on: { done?: () => void, invalid?: (error: any) => void } = {}): void {
    this.notice = null;
    this.actionError = null;
    call.pipe(finalize(() => this.reload())).subscribe({
      next: () => on.done?.(),
      error: error => {
        if (error?.status === 400 && on.invalid) {
          on.invalid(error);
        } else if (error?.status === 404) {
          this.closeReset(user);
          this.actionError = 'This user no longer exists.';
        } else {
          this.actionError = refusal(error, `Could not change ${user.name}.`);
        }
      },
    });
  }

  /**
   * What the page offers on this row (R65): nothing for the owner, whom the API protects (R61), and nothing until
   * it knows who is signed in; on the admin's own row neither Disable nor Remove admin, so they cannot lock themselves out.
   */
  changeable(user: AppUser): { own: boolean } | null {
    const myId = this.myId();
    return user.owner || !myId ? null : { own: user.id === myId };
  }

  ngOnInit(): void {
    this.bottomBar.show(this.bottomBarContent);
    this.readMe();
    this.reload();
  }

  /** Who is signed in decides the own row (R65). */
  private readMe(): void {
    this.meFailed.set(false);
    this.api.getMe().subscribe({
      next: me => this.myId.set(me.id),
      error: () => this.meFailed.set(true),
    });
  }

  /** Retry in the bottom bar: asks again whatever failed. */
  retry(): void {
    if (this.meFailed()) {
      this.readMe();
    }
    this.reload();
  }

  ngOnDestroy(): void {
    this.bottomBar.clear(this.bottomBarContent);
  }

  /** Reads the list again; a read still running is dropped for this one. */
  reload(): void {
    this.reading?.unsubscribe();
    this.loading.set(true);
    this.reading = this.api.getUsers().pipe(finalize(() => this.loading.set(false))).subscribe({
      next: users => {
        this.users.set(users);
        this.loadError.set(null);
      },
      error: error => {
        const failure = loadFailure(error?.status);
        this.loadError.set(failure);
        // No access any more: what was listed can no longer be changed.
        if (!failure.retry) {
          this.users.set(null);
          this.resettingId = null;
          this.actionError = null;
          this.addError = null;
          this.notice = null;
        }
      },
    });
  }
}

/** 403 and 404 come from who and where (R56), so trying again cannot help. */
function loadFailure(status: number | undefined): { message: string, retry: boolean } {
  switch (status) {
    case 403: return { message: 'Only admins can manage users.', retry: false };
    case 404: return { message: 'Users exist only in local mode.', retry: false };
    default: return { message: 'Could not load the users.', retry: true };
  }
}

type TypedUser = ReturnType<typeof emptyNewUser>;

function emptyNewUser() {
  return { name: '', email: '', password: '', admin: false };
}

function sameNewUser(a: TypedUser, b: TypedUser): boolean {
  return a.name === b.name && a.email === b.email && a.password === b.password && a.admin === b.admin;
}
