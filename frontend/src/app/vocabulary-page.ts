import { Component, inject, signal } from '@angular/core';
import { FormGroupDirective, NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { MatListModule } from '@angular/material/list';
import { MatSnackBar } from '@angular/material/snack-bar';
import { VocabularyEntry, VocabularyService } from './vocabulary.service';

@Component({
  imports: [
    MatButtonModule,
    MatFormFieldModule,
    MatIconModule,
    MatInputModule,
    MatListModule,
    ReactiveFormsModule,
  ],
  selector: 'app-vocabulary-page',
  styleUrl: './vocabulary-page.scss',
  templateUrl: './vocabulary-page.html',
})
export class VocabularyPage {
  private readonly service = inject(VocabularyService);
  private readonly snackBar = inject(MatSnackBar);

  protected readonly entries = signal<VocabularyEntry[]>([]);
  protected readonly form = inject(NonNullableFormBuilder).group({
    term: ['', [Validators.required, Validators.pattern(/\S/), Validators.maxLength(200)]],
    translation: ['', [Validators.required, Validators.pattern(/\S/), Validators.maxLength(200)]],
  });

  constructor() {
    this.service.list().subscribe({
      next: (entries) => this.entries.set(entries),
      error: () => this.showError('Vokabeln konnten nicht geladen werden.'),
    });
  }

  protected add(formDirective: FormGroupDirective) {
    if (this.form.invalid) {
      return;
    }
    this.service.add(this.form.getRawValue()).subscribe({
      next: (entry) => {
        this.entries.update((entries) => [...entries, entry]);
        formDirective.resetForm();
      },
      error: () => this.showError('Vokabel konnte nicht gespeichert werden.'),
    });
  }

  protected remove(id: number) {
    this.service.remove(id).subscribe({
      next: () => this.entries.update((entries) => entries.filter((entry) => entry.id !== id)),
      error: () => this.showError('Vokabel konnte nicht gelöscht werden.'),
    });
  }

  private showError(message: string) {
    this.snackBar.open(message, 'OK');
  }
}
