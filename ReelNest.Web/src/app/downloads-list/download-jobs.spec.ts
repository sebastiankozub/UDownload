import { DownloadJob } from '../service/reelnest-api.service';
import { DownloadJobs } from './download-jobs';

describe('DownloadJobs', () => {
  const job = (id: string, state: DownloadJob['state']): DownloadJob => ({
    id, videoId: `v${id}`, videoFormatId: '18', audioFormatId: null, state,
    file: 0, percent: null, size: null, speed: null, eta: null, error: null,
  });

  it('puts the running job first, then the queued ones, then the ended ones last queued first', () => {
    const jobs = new DownloadJobs();
    for (const received of [job('A', 'finished'), job('B', 'failed'), job('C', 'running'), job('D', 'queued'), job('E', 'queued')]) {
      jobs.receive(received);
    }

    expect(jobs.rows().map(row => row.id)).toEqual(['C', 'D', 'E', 'B', 'A']);
  });
});
