import assert from 'node:assert/strict';
import { filterEquipment, getLanguages, parseCatalog, type LabEquipment } from '../src/catalog.ts';

const sample: LabEquipment[] = parseCatalog([
  {
    id: 'LAB-01',
    slug: 'vbnet-winforms',
    title: 'VB.NET WinForms OOP Lab',
    language: 'VB.NET',
    tags: ['WinForms', 'OOP', 'Week 2'],
    summary: 'Browser-compiled VB.NET Windows Forms exercises.',
    path: '/labs/vbnet-winforms/',
    status: 'ready'
  },
  {
    id: 'LAB-02',
    slug: 'sql-sandbox',
    title: 'SQL Query Drill',
    language: 'SQL',
    tags: ['Database', 'SELECT'],
    summary: 'Practice joins and grouping.',
    path: '/labs/sql-sandbox/',
    status: 'ready'
  }
]);

assert.deepEqual(getLanguages(sample), ['SQL', 'VB.NET']);
assert.equal(filterEquipment(sample, '', 'All').length, 2);
assert.equal(filterEquipment(sample, '', 'VB.NET').length, 1);
assert.equal(filterEquipment(sample, 'winforms', 'All')[0]?.id, 'LAB-01');
assert.equal(filterEquipment(sample, 'LAB-02', 'All')[0]?.slug, 'sql-sandbox');
assert.equal(filterEquipment(sample, 'python', 'All').length, 0);
assert.throws(() => parseCatalog({ notAnArray: true }));

console.log('catalog.test.ts: all assertions passed');
