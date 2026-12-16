import { NgModule, inject, provideAppInitializer } from '@angular/core';
import { BrowserModule } from '@angular/platform-browser';

import { FormsModule } from '@angular/forms';
import { PortalModule } from '@angular/cdk/portal';
import { ScrollingModule } from '@angular/cdk/scrolling';
import { provideAnimationsAsync } from '@angular/platform-browser/animations/async';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatCheckboxModule } from '@angular/material/checkbox';
import { MatDialogModule } from '@angular/material/dialog';
import { MatExpansionModule } from '@angular/material/expansion';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { MatSelectModule } from '@angular/material/select';
import { MatMenuModule } from '@angular/material/menu';
import { MatTableModule } from '@angular/material/table';
import { MatToolbarModule } from '@angular/material/toolbar';

import { AppRoutingModule } from './app-routing.module';
import { AppComponent } from './app.component';
import { AppConfig } from './app-config';
import { FileQualityPickerComponent } from './file-quality-picker/file-quality-picker.component';
import { HttpClientModule, provideHttpClient, withInterceptors } from '@angular/common/http';
import { credentialsInterceptor } from './credentials.interceptor';
import { unauthorizedInterceptor } from './unauthorized.interceptor';
import { SignInComponent } from './sign-in/sign-in.component';
import { HomeComponent } from './home/home.component';
import { VideoSearchComponent } from './video-search/video-search.component';
import { VideoDisplayComponent } from './video-display/video-display.component';
import { DownloadsListComponent } from './downloads-list/downloads-list.component';
import { ConfirmDeleteDialogComponent } from './downloads-list/confirm-delete-dialog.component';
import { ConfirmRemoveEmptyFoldersDialogComponent } from './downloads-list/confirm-remove-empty-folders-dialog.component';
import { ConfirmClearQueueDialogComponent } from './confirm-clear-queue-dialog.component';
import { VideoListComponent } from './video-list/video-list.component';
import { PlaylistSearchComponent } from './playlist-search/playlist-search.component';
import { ChannelSearchComponent } from './channel-search/channel-search.component';
import { PasteUrlComponent } from './paste-url/paste-url.component';
import { ProfilesComponent } from './profiles/profiles.component';
import { ConfirmDeleteProfileDialogComponent } from './profiles/confirm-delete-profile-dialog.component';
import { UsersComponent } from './users/users.component';
import { ConfirmUserChangeDialogComponent } from './users/confirm-user-change-dialog.component';
import { ThemesComponent } from './themes/themes.component';



@NgModule({
  declarations: [
    AppComponent,
    FileQualityPickerComponent,
    HomeComponent,
    VideoSearchComponent,
    VideoDisplayComponent,
    DownloadsListComponent,
    ConfirmDeleteDialogComponent,
    ConfirmRemoveEmptyFoldersDialogComponent,
    ConfirmClearQueueDialogComponent,
    VideoListComponent,
    PlaylistSearchComponent,
    ChannelSearchComponent,
    PasteUrlComponent,
    ProfilesComponent,
    ConfirmDeleteProfileDialogComponent,
    UsersComponent,
    ConfirmUserChangeDialogComponent,
    ThemesComponent,
    SignInComponent
  ],
  imports: [
    BrowserModule,
    AppRoutingModule,
    FormsModule,
    PortalModule,
    ScrollingModule,
    MatButtonModule,
    MatCardModule,
    MatCheckboxModule,
    MatDialogModule,
    MatExpansionModule,
    MatFormFieldModule,
    MatInputModule,
    MatProgressSpinnerModule,
    MatSelectModule,
    MatMenuModule,
    MatTableModule,
    MatToolbarModule
  ],
  providers: [
  provideHttpClient(withInterceptors([credentialsInterceptor, unauthorizedInterceptor])),
  provideAppInitializer(() => inject(AppConfig).load()),
  provideAnimationsAsync()

  ],
  bootstrap: [AppComponent]
})
export class AppModule { }
