// Chapter order. Each chapter file pushes its config into AD.chapterFiles;
// we sort by number so adding chapter 5 is: create 05-xxx.js, add a <script>
// tag in index.html. That's it.
AD.chapters = AD.chapterFiles.slice().sort((a, b) => a.number - b.number);

AD.endingPages = [
  'And that is where the story is, for now.',
  'A shared room, a trial shift, and a whole country still to explore.',
  'More chapters coming as life in Australia keeps happening. Cheers for playing.'
];
