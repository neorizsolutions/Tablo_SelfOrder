import React from 'react';
import { AppShell } from '../../../components/layout/AppShell';
import { EmptyState } from '../../../components/feedback/EmptyState';
import { Clock } from 'lucide-react';

export interface PlaceholderPageProps {
  title: string;
  description?: string;
}

export const PlaceholderPage: React.FC<PlaceholderPageProps> = ({
  title,
  description = 'This feature is currently under active development and will be available in upcoming milestone releases.',
}) => {
  return (
    <AppShell title={title}>
      <div className="py-12">
        <EmptyState
          icon={<Clock className="w-8 h-8 text-amber-400 animate-pulse" />}
          title={`${title} Module — Coming Soon`}
          description={description}
        />
      </div>
    </AppShell>
  );
};
