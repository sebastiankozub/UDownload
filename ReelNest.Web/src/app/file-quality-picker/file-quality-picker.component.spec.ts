import { ComponentFixture, TestBed } from '@angular/core/testing';
import { of } from 'rxjs';

import { AppModule } from '../app.module';
import { DiskSpaceRefresh } from '../disk-space-refresh';
import { ProfileList } from '../profiles/profile-list';
import { Profile, StreamImportRequest, ReelNestApiService } from '../service/reelnest-api.service';
import { savedAudioStreams, savedVideoStreams } from '../testing/saved-formats';
import { AvManifest, FileQualityPickerComponent } from './file-quality-picker.component';

const manifest: AvManifest = {
  id: 'ZKhfKFcL7tg', title: 'Saved', url: '', uploadDate: new Date(0), description: '', keywords: [],
  audioStreams: savedAudioStreams, videoStreams: savedVideoStreams,
};

describe('FileQualityPickerComponent', () => {
  let component: FileQualityPickerComponent;
  let fixture: ComponentFixture<FileQualityPickerComponent>;
  let queued: StreamImportRequest[];

  beforeEach(async () => {
    queued = [];
    const api: Partial<ReelNestApiService> = {
      fetchManifest: () => of(manifest),
      postDownload: (request: StreamImportRequest) => { queued.push(request); return of({} as never); },
    };
    await TestBed.configureTestingModule({
      imports: [AppModule],
      providers: [{ provide: ReelNestApiService, useValue: api }],
    }).compileComponents();

    fixture = TestBed.createComponent(FileQualityPickerComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  const useProfile = (profile: Profile) => TestBed.inject(ProfileList).profiles.set([profile]);
  const open = () => {
    component.resourceId = manifest.id;
    component.fetchAvManifest();
    fixture.detectChanges();
  };

  it('should create', () => {
    expect(component).toBeTruthy();
  });

  it('selects nothing for a profile without defaults', () => {
    useProfile({ id: 'a', name: 'Default', current: true });

    open();

    expect(component.selection.canQueue).toBeFalse();
  });

  it('starts with the preselection of the current profile, which stays changeable (USER-6)', () => {
    useProfile({ id: 'a', name: 'Default', current: true, defaults: { downloadKind: 'merge', maxHeight: 720, container: 'mp4' } });

    open();

    expect(component.isSelected('video', '136')).toBeTrue();
    expect(component.isSelected('audio', '140')).toBeTrue();
    expect(component.statusMessage()).toContain('136');

    component.pick('video', '136');
    component.pick('audio', '251');
    component.downloadStreams();

    expect(queued).toEqual([{ videoId: manifest.id, audioFormatIds: ['251'], videoFormatIds: [] }]);
  });

  it('queueing refreshes the top bar, so Clear queue follows the waiting downloads (R98)', () => {
    useProfile({ id: 'a', name: 'Default', current: true });
    open();
    const refresh = spyOn(TestBed.inject(DiskSpaceRefresh), 'request');
    component.pick('audio', '251');

    component.downloadStreams();

    expect(queued.length).toBe(1);
    expect(refresh).toHaveBeenCalledTimes(1);
  });
});
