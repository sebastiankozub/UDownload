import { NgModule } from '@angular/core';
import { RouterModule, Routes } from '@angular/router';
import { HomeComponent } from './home/home.component';
import { FileQualityPickerComponent } from './file-quality-picker/file-quality-picker.component';
import { VideoSearchComponent } from './video-search/video-search.component';
import { VideoDisplayComponent } from './video-display/video-display.component';
import { DownloadsListComponent } from './downloads-list/downloads-list.component';
import { PlaylistSearchComponent } from './playlist-search/playlist-search.component';
import { ChannelSearchComponent } from './channel-search/channel-search.component';
import { PasteUrlComponent } from './paste-url/paste-url.component';
import { ProfilesComponent } from './profiles/profiles.component';
import { SignInComponent } from './sign-in/sign-in.component';
import { UsersComponent } from './users/users.component';
import { ThemesComponent } from './themes/themes.component';

const routes: Routes = [
  { path: '', component: HomeComponent },
  { path: 'video-search', component: VideoSearchComponent },
  { path: 'search', redirectTo: 'video-search', pathMatch: 'full' },
  { path: 'playlist-search', component: PlaylistSearchComponent },
  { path: 'channel-search', component: ChannelSearchComponent },
  { path: 'paste-url', component: PasteUrlComponent },
  { path: 'manifest/:videoId', component: FileQualityPickerComponent },
  { path: 'file-quality-picker', component: FileQualityPickerComponent },
  { path: 'downloads', component: DownloadsListComponent },
  { path: 'video-display', component: VideoDisplayComponent },
  { path: 'profiles', component: ProfilesComponent },
  { path: 'themes', component: ThemesComponent },
  { path: 'users', component: UsersComponent },
  { path: 'sign-in', component: SignInComponent }
];

@NgModule({
  imports: [RouterModule.forRoot(routes)],
  exports: [RouterModule]
})
export class AppRoutingModule { }
