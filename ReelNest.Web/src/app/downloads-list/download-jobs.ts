import { DownloadJob } from '../service/reelnest-api.service';

/** The download jobs one stream of `api/Downloads/stream` brought, kept in the API's queue order (R95). */
export class DownloadJobs {
  private jobs: DownloadJob[] = [];

  get count(): number {
    return this.jobs.length;
  }

  clear(): void {
    this.jobs = [];
  }

  /**
   * Takes a job's latest state in place of the one with its id. True when a job this list held queued or
   * running is now finished: the files changed (R97); a job first received finished is not.
   */
  receive(job: DownloadJob): boolean {
    const index = this.jobs.findIndex(held => held.id === job.id);
    if (index < 0) {
      this.jobs.push(job);
      return false;
    }

    const before = this.jobs[index];
    this.jobs[index] = job;
    return job.state === 'finished' && (before.state === 'queued' || before.state === 'running');
  }

  /** A job dropped from the queue leaves the list (R98); an unknown id changes nothing. */
  drop(id: string): void {
    this.jobs = this.jobs.filter(job => job.id !== id);
  }

  /** R97: the running job first, then the queued ones in queue order, then the ended ones, the last queued first. */
  rows(): DownloadJob[] {
    const inState = (...states: DownloadJob['state'][]) => this.jobs.filter(job => states.includes(job.state));
    return [...inState('running'), ...inState('queued'), ...inState('finished', 'failed').reverse()];
  }

  /** E.g. `1 downloading · 2 waiting`; empty when no job is running or queued. */
  summary(): string {
    const running = this.jobs.filter(job => job.state === 'running').length;
    const queued = this.jobs.filter(job => job.state === 'queued').length;
    return [
      running ? `${running} downloading` : '',
      queued ? `${queued} waiting` : '',
    ].filter(part => part).join(' · ');
  }
}
