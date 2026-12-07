import { VideoResult } from '../service/utube.service';
import { VideoList } from './video-list';

describe('VideoList', () => {
  const few: VideoResult = { id: 'a1', title: 'Few views', viewCount: 10 };
  const many: VideoResult = { id: 'b2', title: 'Many views', viewCount: 1000 };
  const some: VideoResult = { id: 'c3', title: 'Some views', viewCount: 100 };

  function titles(list: VideoList): string[] {
    return list.sorted.map(video => video.title);
  }

  it('keeps arrival order', () => {
    const list = new VideoList();

    list.add(few);
    list.add(many);
    list.add(some);

    expect(titles(list)).toEqual(['Few views', 'Many views', 'Some views']);
  });

  it('cycles a sort through descending, ascending and arrival order', () => {
    const list = new VideoList();
    list.add(few);
    list.add(many);
    list.add(some);

    list.sortBy('views');
    expect(titles(list)).toEqual(['Many views', 'Some views', 'Few views']);
    expect(list.sortDirection).toBe('desc');

    list.sortBy('views');
    expect(titles(list)).toEqual(['Few views', 'Some views', 'Many views']);
    expect(list.sortDirection).toBe('asc');

    list.sortBy('views');
    expect(titles(list)).toEqual(['Few views', 'Many views', 'Some views']);
    expect(list.sortKey).toBe('relevance');
  });

  it('keeps the sort when videos are added and when the list is cleared', () => {
    const list = new VideoList();
    list.add(few);
    list.add(many);
    list.add(some);
    list.sortBy('views');

    list.add({ id: 'd4', title: 'Between', viewCount: 500 });
    expect(titles(list)).toEqual(['Many views', 'Between', 'Some views', 'Few views']);

    list.clear();
    list.add(few);
    list.add({ id: 'e5', title: 'Newest', viewCount: 50 });
    expect(titles(list)).toEqual(['Newest', 'Few views']);
    expect(list.sortKey).toBe('views');
    expect(list.sortDirection).toBe('desc');
  });
});
