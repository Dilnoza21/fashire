// Mirrors the backend DTOs (camelCase JSON).

export type Role = "Client" | "Designer" | "Admin";

export interface DesignerSummary {
  isPro: boolean; isPromoted: boolean; completedOrdersCount: number; skillScore: number; availableBalance: number;
  remainingProposals: number | null; specialization: string; city: string; bio: string; rating: number; ratingCount: number;
}
export interface User {
  id: string; phoneNumber: string; fullName: string; role: Role; violationCount: number; isChatMutedUntil: string | null;
  designer: DesignerSummary | null;
}
export interface AuthResponse {
  accessToken: string; expiresAt: string; refreshToken: string; refreshExpiresAt: string; isNewUser: boolean; user: User;
}

export interface FabricSpec { name: string; composition: string | null; purpose: string }
export interface TechPack {
  garmentType: string | null; targetGroup: string | null; silhouette: string | null; fabrics: FabricSpec[];
  sizeRange: string | null; quantity: number | null; constructionDetails: string[]; requiredWork: string[];
  complexity: "Oddiy" | "O'rta" | "Murakkab"; complexityReason: string;
  estimatedPriceUzsMin: number | null; estimatedPriceUzsMax: number | null; priceReasoning: string; missingInfo: string[];
}
export interface StructuredTz {
  title: string; category: string; summary: string; deliverables: string[]; requiredFiles: string[]; skills: string[];
  suggestedBudgetUzs: number | null; suggestedDeadlineDays: number | null; tags: string[]; openQuestions: string[];
  source: string; techPack: TechPack | null;
}

export interface Order {
  id: string; clientId: string; clientName: string; title: string; rawDescription: string; structuredTz: StructuredTz | null;
  tags: string[]; budgetAmount: number; deadlineDays: number; isUrgentTop: boolean; urgentUntil: string | null; status: string;
  proposalsCount: number; alreadyApplied: boolean | null; createdAt: string;
}
export interface CreateOrderResult { order: Order; payment: unknown }

export interface DesignerMatch {
  designerId: string; fullName: string; isPro: boolean; matchScore: number; reason: string; matchedSkills: string[];
  topWorkImageUrls: string[]; source: string;
}

export interface StyleProfile { workType: string; garmentType: string | null; silhouette: string | null; styleKeywords: string[]; techniques: string[] }
export interface PortfolioItem {
  id: string; designerId: string; title: string; description: string; imageUrl: string; aiTags: string[]; aiStatus: string;
  isVerifiedWork: boolean; sourceContractId: string | null; createdAt: string; style: StyleProfile | null;
}
export interface Skill { tag: string; score: number; verifiedCount: number }
export interface StyleSummary {
  topStyleKeywords: string[]; topGarmentTypes: string[]; topTechniques: string[]; topWorkTypes: string[]; analyzedWorks: number; verifiedWorks: number;
}
export interface DesignerProfile {
  id: string; fullName: string; specialization: string; city: string; bio: string; isPro: boolean; isPromoted: boolean;
  completedOrdersCount: number; skillScore: number; rating: number; ratingCount: number; skills: Skill[]; portfolio: PortfolioItem[];
  style: StyleSummary;
}

export interface Proposal {
  id: string; orderId: string; orderTitle: string; designerId: string; designerName: string; designerIsPro: boolean;
  proposedPrice: number; proposedDays: number; coverLetter: string; isProPriority: boolean; status: string; createdAt: string;
}

export interface OriginalityWarning {
  similarWorkId: string; similarWorkType: "portfolio" | "contract"; similarDesignerId: string; similarWorkTitle: string | null;
  similarWorkImageUrl: string | null; similarityPercent: number; hammingDistance: number; message: string; checkedAt: string;
}
export interface Dispute { id: string; contractId: string; openedByName: string; reason: string; status: string; adminNote: string | null; createdAt: string }
export interface Contract {
  id: string; orderId: string; orderTitle: string; proposalId: string; clientId: string; clientName: string; designerId: string;
  designerName: string; totalAmount: number; commissionPercent: number; commissionAmount: number; designerNetAmount: number;
  status: "AwaitingFunding" | "Funded" | "Submitted" | "Approved" | "Disputed" | "Refunded";
  previewStatus: "None" | "Processing" | "Ready" | "Failed"; watermarkedPreviewUrl: string | null; hasDeliverable: boolean;
  deliverableFileName: string | null; fundedAt: string | null; submittedAt: string | null; autoReleaseAt: string | null;
  approvedAt: string | null; createdAt: string; dispute: Dispute | null; clientRating: number | null;
  originalityWarning: OriginalityWarning | null;
}
export interface PaymentResult { transactionId: string; status: string; provider: string; amount: number; purpose: string; checkoutUrl: string | null; sandbox: boolean }
export interface DeliverableLink { url: string; fileName: string; expiresAt: string }

export interface ChatMessage {
  id: string; orderId: string; senderId: string; receiverId: string; content: string; isBlocked: boolean; blockReason: string | null; sentAt: string;
}
export interface SendMessageResult { message: ChatMessage; delivered: boolean; warning: string | null; violationCount: number; mutedUntil: string | null }

export interface AdminUser { id: string; phoneNumber: string; fullName: string; role: Role; isPro: boolean }

export interface ConversationInfo { peerId: string; peerName: string; orderTitle: string; contract: Contract | null }

export interface DesignerCard {
  id: string; fullName: string; specialization: string; city: string; isPro: boolean; isPromoted: boolean; completedOrdersCount: number;
  skillScore: number; rating: number; ratingCount: number; verifiedWorksCount: number; topTags: string[]; coverImageUrl: string | null;
}
