import { NgModule } from '@angular/core';
import { BrowserModule } from '@angular/platform-browser';

import { FormsModule } from '@angular/forms';
import { PortalModule } from '@angular/cdk/portal';
import { ScrollingModule } from '@angular/cdk/scrolling';
import { provideAnimationsAsync } from '@angular/platform-browser/animations/async';
import { MatButtonModule } from '@angular/material/button';
import { MatCheckboxModule } from '@angular/material/checkbox';
import { MatExpansionModule } from '@angular/material/expansion';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { MatToolbarModule } from '@angular/material/toolbar';

import { AppRoutingModule } from './app-routing.module';
import { AppComponent } from './app.component';
import { FileQualityPickerComponent } from './file-quality-picker/file-quality-picker.component';
import { CheckboxListComponent } from './file-quality-picker/checkbox-list/checkbox-list.component';
import { HttpClientModule, provideHttpClient } from '@angular/common/http';
import { HomeComponent } from './home/home.component';
import { VideoSearchComponent } from './video-search/video-search.component';
import { VideoDisplayComponent } from './video-display/video-display.component';
import { DownloadsListComponent } from './downloads-list/downloads-list.component';
import { VideoListComponent } from './video-list/video-list.component';



@NgModule({
  declarations: [
    AppComponent,
    FileQualityPickerComponent,
    HomeComponent,
    VideoSearchComponent,
    VideoDisplayComponent,
    DownloadsListComponent,
    VideoListComponent
  ],
  imports: [
    BrowserModule,
    AppRoutingModule,
    FormsModule,
    PortalModule,
    ScrollingModule,
    MatButtonModule,
    MatCheckboxModule,
    MatExpansionModule,
    MatFormFieldModule,
    MatInputModule,
    MatSelectModule,
    MatToolbarModule,
    CheckboxListComponent
],
  providers: [
  provideHttpClient(),
  provideAnimationsAsync()

  ],
  bootstrap: [AppComponent]
})
export class AppModule { }
